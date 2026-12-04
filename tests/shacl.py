"""Validate the extended example against the DDI 4.0 public review SHACL shapes (issue #1).

Run from the tests folder:
    pip install pyshacl
    node run.mjs --write-nt extended.nt
    python shacl.py extended.nt

The shapes file (about 110,000 lines) is downloaded on each run; validation takes about 20 seconds.
"""
import sys
import urllib.request

import pyshacl
from rdflib import Graph, Namespace, URIRef

SHAPES_URL = "https://docs.ddialliance.org/DDI-Lifecycle/dev/output/lifecycle40.shacl.ttl"
SH = Namespace("http://www.w3.org/ns/shacl#")
LC = "https://rdf-vocabulary.ddialliance.org/lifecycle#"


def short(node) -> str:
    return str(node).replace(LC, "lifecycle:")


def main(data_file: str) -> int:
    data = Graph().parse(data_file, format="nt")
    with urllib.request.urlopen(SHAPES_URL) as response:
        shapes = Graph().parse(data=response.read().decode("utf-8"), format="turtle")

    conforms, report, _ = pyshacl.validate(data, shacl_graph=shapes, inference="none")
    if conforms:
        print(f"PASS  #1 SHACL: {len(data)} triples conform to the DDI 4.0 public review shapes")
        return 0

    print("FAIL  #1 SHACL: violations against the DDI 4.0 public review shapes")
    for result in report.subjects(SH.resultSeverity, None):
        focus = report.value(result, SH.focusNode)
        if not isinstance(focus, URIRef):
            focus = "[" + ", ".join(f"{short(p)}={o}" for p, o in data.predicate_objects(focus)) + "]"
        print(f"      {short(focus)} | path {short(report.value(result, SH.resultPath))}"
              f" | {str(report.value(result, SH.resultMessage))[:120]}")
    return 1


if __name__ == "__main__":
    sys.exit(main(sys.argv[1] if len(sys.argv) > 1 else "extended.nt"))
