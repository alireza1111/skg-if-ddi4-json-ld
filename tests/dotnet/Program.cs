// Second-processor check for issue #1: the same core checks as tests/run.mjs,
// using dotNetRDF's JSON-LD 1.1 processor.
// Run from the repo root: dotnet run --project tests/dotnet
using Newtonsoft.Json.Linq;
using VDS.RDF;
using VDS.RDF.JsonLd;
using VDS.RDF.JsonLd.Syntax;
using VDS.RDF.Parsing;


const string ExtUrl = "https://alireza1111.github.io/skg-if-ddi4-json-ld/contexts/ddi4-extension.jsonld";
const string DdiStudy = "https://alireza1111.github.io/skg-if-ddi4-json-ld/ns#ddiStudy";
const string Lc = "https://rdf-vocabulary.ddialliance.org/lifecycle#";

var root = FindRepoRoot();
string RepoFile(string path) => File.ReadAllText(Path.Combine(root, path));

// Local extension context (working copy); remote contexts fetched once and cached.
var http = new HttpClient();
http.DefaultRequestHeaders.Accept.ParseAdd("application/ld+json, application/json");
var cache = new Dictionary<Uri, JToken>();
RemoteDocument Loader(Uri uri, JsonLdLoaderOptions _)
{
    if (!cache.TryGetValue(uri, out var doc))
    {
        var text = uri.AbsoluteUri == ExtUrl
            ? RepoFile("contexts/ddi4-extension.jsonld")
            : http.GetStringAsync(uri).GetAwaiter().GetResult();
        cache[uri] = doc = JToken.Parse(text);
    }
    return new RemoteDocument { DocumentUrl = uri, Document = doc };
}
JsonLdProcessorOptions Options() => new()
{
    ProcessingMode = JsonLdProcessingMode.JsonLd11,
    DocumentLoader = Loader,
};

IGraph ToGraph(string json)
{
    var store = new TripleStore();
    new JsonLdParser(Options()).Load(store, new StringReader(json));
    var g = new Graph();
    foreach (var graph in store.Graphs) g.Merge(graph);
    return g;
}

if (args.Contains("--dump"))
{
    // Print the plain example as N-Triples, for comparing processors.
    foreach (var t in ToGraph(RepoFile("examples/product-skg-if.jsonld")).Triples) Console.WriteLine(t.ToString());
    return 0;
}

var failed = 0;
void Test(string name, Func<string?> body)
{
    try { var note = body(); Console.WriteLine($"PASS  {name}{(note is null ? "" : $"\n      {note}")}"); }
    catch (Exception e)
    {
        failed++;
        Console.WriteLine($"FAIL  {name}");
        for (var ex = e; ex is not null; ex = ex.InnerException)
            Console.WriteLine($"      {ex.GetType().Name}{(ex is JsonLdProcessorException j ? $" ({j.ErrorCode})" : "")}: {ex.Message}");
    }
}
void Assert(bool cond, string msg) { if (!cond) throw new Exception(msg); }

var plainJson = RepoFile("examples/product-skg-if.jsonld");
var extJson = RepoFile("examples/product-skg-if-ddi4.jsonld");
var negJson = RepoFile("tests/negative-top-level-ddi-context.jsonld");

Test("#2 DDI 4 context at the top level is rejected (protected terms)", () =>
{
    try { JsonLdProcessor.Expand(JToken.Parse(negJson), Options()); }
    catch (JsonLdProcessorException e)
    {
        Assert(e.ErrorCode == JsonLdErrorCode.ProtectedTermRedefinition, $"failed, but with {e.ErrorCode}");
        return $"error: {e.ErrorCode}";
    }
    throw new Exception("expanded without error, expected a protected-term error");
});

IGraph? plain = null, ext = null;
Test("#1 both examples parse to RDF", () =>
{
    plain = ToGraph(plainJson);
    ext = ToGraph(extJson);
    return $"plain: {plain.Triples.Count} triples, extended: {ext.Triples.Count} triples";
});

Test("#1 inside ddi_study only DDI 4 terms; ddi_study links the product to a lifecycle:StudyUnit", () =>
{
    var link = ext!.Triples.Where(t => t.Predicate is IUriNode p && p.Uri.AbsoluteUri == DdiStudy).ToList();
    Assert(link.Count == 1, $"expected one ddiStudy triple, found {link.Count}");
    var ddiNodes = new HashSet<INode> { link[0].Object };
    for (var grew = true; grew;)
    {
        grew = false;
        foreach (var t in ext.Triples)
            if (ddiNodes.Contains(t.Subject) && t.Object is not ILiteralNode && ddiNodes.Add(t.Object)) grew = true;
    }
    var ddiTriples = ext.Triples.Where(t => ddiNodes.Contains(t.Subject)).ToList();
    // DDI 4 predicates and types only, plus RDF list structure (DDI 4's ordered "...List" properties).
    var foreign = ddiTriples.Where(t =>
        !((IUriNode)t.Predicate).Uri.AbsoluteUri.StartsWith(Lc)
        && ((IUriNode)t.Predicate).Uri.AbsoluteUri is not (RdfSpecsHelper.RdfListFirst or RdfSpecsHelper.RdfListRest)
        && !(((IUriNode)t.Predicate).Uri.AbsoluteUri == RdfSpecsHelper.RdfType
             && t.Object is IUriNode o && o.Uri.AbsoluteUri.StartsWith(Lc))).ToList();
    Assert(foreign.Count == 0, $"non-DDI triples inside ddi_study: {string.Join("; ", foreign)}");
    var isStudy = ddiTriples.Any(t => t.Subject.Equals(link[0].Object)
        && t.Object is IUriNode o && o.Uri.AbsoluteUri == Lc + "StudyUnit");
    Assert(isStudy, "the ddi_study value is not typed lifecycle:StudyUnit");
    return $"{ddiTriples.Count} triples inside ddi_study, all in the DDI 4 namespace";
});

Test("#1 RDF: the extended graph contains the whole plain graph (blank nodes matched)", () =>
{
    Assert(ext!.HasSubGraph(plain!), "plain graph is not a subgraph of the extended graph");
    return $"{plain!.Triples.Count} plain triples found in the extended graph; {ext.Triples.Count - plain.Triples.Count} extra";
});

Console.WriteLine(failed > 0 ? $"\n{failed} test(s) failed" : "\nAll tests passed");
return failed > 0 ? 1 : 0;

static string FindRepoRoot()
{
    for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        if (Directory.Exists(Path.Combine(dir.FullName, "examples")) && Directory.Exists(Path.Combine(dir.FullName, "contexts")))
            return dir.FullName;
    throw new DirectoryNotFoundException("repo root (with examples/ and contexts/) not found");
}
