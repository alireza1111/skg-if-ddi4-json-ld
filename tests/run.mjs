// Automated JSON-LD checks for issues #1, #2 and #6, using jsonld.js.
// Run: cd tests && npm install && npm test
//
// Remote contexts (SKG-IF, DDI 4.0 PR) are fetched over the network. The
// repo's own extension context is read from the working copy, so local edits
// are tested before they reach GitHub Pages.
import { readFile } from 'node:fs/promises';
import { isDeepStrictEqual } from 'node:util';
import jsonld from 'jsonld';
import canonize from 'rdf-canonize';

const root = new URL('../', import.meta.url);
const EXT_URL = 'https://alireza1111.github.io/skg-if-ddi4-json-ld/contexts/ddi4-extension.jsonld';
const DDI_CTX_URL = 'https://docs.ddialliance.org/DDI-Lifecycle/dev/output/lifecycle40.context.jsonld';
const DDI_STUDY = 'https://alireza1111.github.io/skg-if-ddi4-json-ld/ns#ddiStudy';
const LC = 'https://rdf-vocabulary.ddialliance.org/lifecycle#';
const FOAF_NAME = 'http://xmlns.com/foaf/0.1/name';
const RDF = 'http://www.w3.org/1999/02/22-rdf-syntax-ns#';
const RDF_TYPE = `${RDF}type`;

// --- document loader: local extension context, cached remote contexts -------
const nodeLoader = jsonld.documentLoaders.node();
const cache = new Map();
async function documentLoader(url) {
  if (url === EXT_URL) {
    const document = JSON.parse(await readFile(new URL('contexts/ddi4-extension.jsonld', root), 'utf8'));
    return { contextUrl: null, documentUrl: url, document };
  }
  if (!cache.has(url)) cache.set(url, nodeLoader(url));
  return cache.get(url);
}
const opts = { documentLoader };
const load = async (path) => JSON.parse(await readFile(new URL(path, root), 'utf8'));

// --- tiny test harness ---------------------------------------------------------
let failed = 0;
async function test(name, fn) {
  try {
    const note = await fn();
    console.log(`PASS  ${name}${note ? `\n      ${note}` : ''}`);
  } catch (e) {
    failed++;
    console.log(`FAIL  ${name}\n      ${e.message}`);
  }
}
function assert(cond, msg) { if (!cond) throw new Error(msg); }

// Collect every compact key used inside a JSON value (keywords excluded).
function keysIn(value, out = new Set()) {
  if (Array.isArray(value)) value.forEach((v) => keysIn(v, out));
  else if (value && typeof value === 'object') {
    for (const [k, v] of Object.entries(value)) {
      if (!k.startsWith('@')) out.add(k);
      keysIn(v, out);
    }
  }
  return out;
}

// Collect every predicate IRI and @type inside an expanded JSON-LD value.
function expandedTerms(value, out = { props: new Set(), types: new Set() }) {
  if (Array.isArray(value)) value.forEach((v) => expandedTerms(v, out));
  else if (value && typeof value === 'object') {
    for (const [k, v] of Object.entries(value)) {
      // In a value object, @type is a datatype (e.g. xsd:string), not a class.
      if (k === '@type' && !('@value' in value)) [].concat(v).forEach((t) => out.types.add(t));
      else if (k === '@type') continue;
      else if (!k.startsWith('@')) out.props.add(k);
      expandedTerms(v, out);
    }
  }
  return out;
}

const termKey = (t) => `${t.termType}|${t.value}`;
const quadKey = (q) => [q.subject, q.predicate, q.object, q.graph]
  .map((t) => `${termKey(t)}|${t.datatype?.value ?? ''}|${t.language ?? ''}`).join(' ');

// --- data ------------------------------------------------------------------------
const plain = await load('examples/product-skg-if.jsonld');
const extended = await load('examples/product-skg-if-ddi4.jsonld');
const negative = await load('tests/negative-top-level-ddi-context.jsonld');
const ddiContext = (await documentLoader(DDI_CTX_URL)).document['@context'];

// --- #2: negative test -------------------------------------------------------------
await test('#2 DDI 4 context at the top level is rejected (protected terms)', async () => {
  try {
    await jsonld.expand(negative, opts);
  } catch (e) {
    const code = e.details?.code ?? e.message;
    assert(/protected term/i.test(code), `failed, but for another reason: ${code}`);
    return `error: ${code}`;
  }
  throw new Error('expanded without error, expected a protected-term error');
});

// --- #1: the real extended example ---------------------------------------------------
let expandedExt;
await test('#1 real example product-skg-if-ddi4.jsonld expands', async () => {
  expandedExt = await jsonld.expand(extended, opts);
  assert(expandedExt.length > 0, 'expanded to nothing');
});

await test('#1 ddi_study expands to its IRI, and everything inside it to the DDI 4 namespace', async () => {
  const nodes = expandedExt.flatMap((n) => n['@graph'] ?? [n]);
  const block = nodes.flatMap((n) => n[DDI_STUDY] ?? []);
  assert(block.length > 0, `${DDI_STUDY} not found in expanded output`);
  const { props, types } = expandedTerms(block);
  const outside = [...props, ...types].filter((iri) => !iri.startsWith(LC));
  assert(props.size > 0, 'no properties found inside ddi_study');
  assert(outside.length === 0, `terms outside the DDI 4 namespace: ${outside.join(', ')}`);
  return `${props.size} properties, types: ${[...types].map((t) => t.replace(LC, 'lifecycle:')).join(', ')}`;
});

await test('#1 every term used inside ddi_study is defined in the DDI 4 context (no @vocab fallback)', async () => {
  const used = [...keysIn(extended['@graph'][0].ddi_study)];
  const undefinedTerms = used.filter((k) => !(k in ddiContext));
  assert(undefinedTerms.length === 0, `not defined in the DDI 4 context (typo?): ${undefinedTerms.join(', ')}`);
  return `${used.length} terms checked: ${used.join(', ')}`;
});

await test('#1 inside ddi_study, protected "name"/"description" take their DDI 4 meaning; outside, SKG-IF', async () => {
  const doc = structuredClone(extended);
  Object.assign(doc['@graph'][0].ddi_study, { name: 'Study name', description: 'Study description' });
  const json = JSON.stringify(await jsonld.expand(doc, opts));
  assert(json.includes(`"${LC}name"`), 'name inside ddi_study did not expand to lifecycle#name');
  assert(json.includes(`"${LC}description"`), 'description inside ddi_study did not expand to lifecycle#description');
  assert(json.includes(`"${FOAF_NAME}"`), 'the person\'s name outside ddi_study no longer expands to foaf:name');
  return 'lifecycle#name, lifecycle#description inside; foaf:name outside';
});

// --- #1: RDF comparison ------------------------------------------------------------------
await test('#1 RDF: extended = all plain triples + only the DDI 4 triples', async () => {
  const plainQuads = await jsonld.toRDF(plain, opts);
  const extQuads = await jsonld.toRDF(extended, opts);

  // The DDI part: the ddiStudy link, plus every triple reachable from its object.
  const links = extQuads.filter((q) => q.predicate.value === DDI_STUDY);
  assert(links.length > 0, 'no ddiStudy triple in the extended RDF');
  const ddiNodes = new Set(links.map((q) => termKey(q.object)));
  for (let grew = true; grew;) {
    grew = false;
    for (const q of extQuads) {
      if (ddiNodes.has(termKey(q.subject)) && q.object.termType !== 'Literal' && !ddiNodes.has(termKey(q.object))) {
        ddiNodes.add(termKey(q.object)); grew = true;
      }
    }
  }
  const isDdi = (q) => q.predicate.value === DDI_STUDY || ddiNodes.has(termKey(q.subject));
  const ddiQuads = extQuads.filter(isDdi);
  const rest = extQuads.filter((q) => !isDdi(q));

  // Only DDI 4 predicates and types in the DDI part (plus RDF list structure, used by
  // DDI 4's ordered "...List" properties).
  const RDF_LIST = new Set([`${RDF}first`, `${RDF}rest`]);
  const foreign = ddiQuads.filter((q) => q.predicate.value !== DDI_STUDY
    && !q.predicate.value.startsWith(LC)
    && !RDF_LIST.has(q.predicate.value)
    && !(q.predicate.value === RDF_TYPE && q.object.value.startsWith(LC)));
  assert(foreign.length === 0, `non-DDI triples in the DDI part: ${foreign.map(quadKey).join('; ')}`);

  // What remains must be the plain graph exactly (compared canonically, so blank nodes match).
  const [a, b] = await Promise.all([
    canonize.canonize(plainQuads, { algorithm: 'RDFC-1.0' }),
    canonize.canonize(rest, { algorithm: 'RDFC-1.0' }),
  ]);
  assert(a === b, 'the extended graph without the DDI part is not identical to the plain graph');
  return `plain: ${plainQuads.length} triples; extended: ${extQuads.length} = ${rest.length} plain + ${ddiQuads.length} DDI`;
});

// --- #6: plain SKG-IF clients ----------------------------------------------------------------
await test('#6 plain JSON client: ignoring ddi_study gives exactly the plain response', async () => {
  const view = structuredClone(extended);
  view['@context'] = view['@context'].filter((c) => c !== EXT_URL);
  for (const p of view['@graph']) delete p.ddi_study;
  assert(isDeepStrictEqual(view, plain), 'JSON differs from the plain example beyond ddi_study and the context entry');
  return 'identical JSON after dropping ddi_study and the extension context entry';
});

await test('#6 JSON-LD client using only the SKG-IF contexts: same compacted result plus one ddiStudy key', async () => {
  const skgCtx = plain['@context'];
  const fromPlain = await jsonld.compact(plain, skgCtx, opts);
  const fromExt = await jsonld.compact(extended, skgCtx, opts);
  const nodes = fromExt['@graph'] ?? [fromExt];
  const extraKeys = new Set();
  for (const n of nodes) for (const k of Object.keys(n)) if (k.includes('ddiStudy')) { extraKeys.add(k); delete n[k]; }
  assert(extraKeys.size === 1, `expected one ddiStudy key, found: ${[...extraKeys].join(', ') || 'none'}`);
  assert(isDeepStrictEqual(fromExt, fromPlain), 'compacted SKG-IF view differs from the plain response');
  return `only extra key: ${[...extraKeys][0]}`;
});

// --- export for SHACL validation (tests/shacl.py) ---------------------------------------
// `node run.mjs --write-nt <file>` writes the extended example as N-Triples, all in the
// default graph, because SHACL validates a single graph.
const ntIndex = process.argv.indexOf('--write-nt');
if (ntIndex > 0) {
  const { writeFile } = await import('node:fs/promises');
  const quads = (await jsonld.toRDF(extended, opts)).map((q) => ({ ...q, graph: { termType: 'DefaultGraph', value: '' } }));
  await writeFile(process.argv[ntIndex + 1], canonize.NQuads.serialize(quads));
  console.log(`\nWrote ${quads.length} triples to ${process.argv[ntIndex + 1]}`);
}

console.log(failed ? `\n${failed} test(s) failed` : '\nAll tests passed');
process.exitCode = failed ? 1 : 0;
