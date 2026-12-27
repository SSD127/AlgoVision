"""AlgoVision entegrasyonu: McCabe sayımı, bağımlılık çözümü, risk ve /api/v1/analyze sözleşmesi."""

import pytest

from app.algovision import AlgoVisionRequest, SourceFile, analyze
from app.core.graph_engine import GraphAnalyzer
from app.core.orchestrator import _mccabe
from app.core.parser import parse_file
from app.core.risk import calculate_risk_level


def run(files: dict[str, str]) -> dict:
    return analyze(AlgoVisionRequest(files=[SourceFile(path=p, content=c) for p, c in files.items()]))


def methods(path: str, code: str) -> dict[str, dict]:
    return {m["name"]: m for m in run({path: code})["files"][0]["methods"]}


# Her örnek: if (1) + && (1) + || (1) + iki case (2) + başlangıç (1) = 6
@pytest.mark.parametrize(("path", "language", "code"), [
    ("a.cs", "csharp", "class A{int F(int a,int b){if(a>0&&b>0||a<5)return 1;switch(a){case 1:return 2;case 2:return 3;default:return 4;}}}"),
    ("A.java", "java", "class A{int f(int a,int b){if(a>0&&b>0||a<5)return 1;switch(a){case 1:return 2;case 2:return 3;default:return 4;}}}"),
    ("a.js", "javascript", "function f(a,b){if(a>0&&b>0||a<5)return 1;switch(a){case 1:return 2;case 2:return 3;default:return 4;}}"),
    ("a.ts", "typescript", "function f(a:number,b:number){if(a>0&&b>0||a<5)return 1;switch(a){case 1:return 2;case 2:return 3;default:return 4;}}"),
    ("a.c", "c", "int f(int a,int b){if(a>0&&b>0||a<5)return 1;switch(a){case 1:return 2;case 2:return 3;default:return 4;}}"),
    ("a.cpp", "cpp", "int f(int&& a,int b){if(a>0&&b>0||a<5)return 1;switch(a){case 1:return 2;case 2:return 3;default:return 4;}}"),
    ("a.py", "python", "def f(a, b):\n  if a > 0 and b > 0 or a < 5:\n    return 1\n  match a:\n    case 1: return 2\n    case 2: return 3\n    case _: return 4\n"),
])
def test_mccabe_matches_hand_count_in_every_language(path, language, code):
    fn = parse_file(path, code, language)["functions"][0]
    assert _mccabe(fn["branch_count"], fn["loop_count"]) == 6
    assert fn["parameter_count"] == 2


def test_csharp_switch_expression_counts_arms_except_discard():
    code = "class A{int F(int a)=>a switch{1=>10,2=>20,_=>0};}"
    assert methods("a.cs", code)["F"]["cyclomatic_complexity"] == 3


def test_nested_function_is_not_counted_twice():
    found = methods("a.py", "def outer(x):\n  def inner(y):\n    if y: return 1\n    return 2\n  return inner(x)\n")
    assert found["outer"]["cyclomatic_complexity"] == 1
    assert found["inner"]["cyclomatic_complexity"] == 2


def test_with_statement_is_not_a_decision():
    assert methods("a.py", "def f(p):\n  with open(p) as h:\n    return h\n")["f"]["cyclomatic_complexity"] == 1


def test_interface_and_cpp_variables_are_not_functions():
    assert methods("a.cs", "interface I{void F();} class A{void G(){}}").keys() == {"G"}
    assert methods("a.cpp", "int x = 1;\nint f(){ int y = 2; return y; }").keys() == {"f"}


def test_parameters_and_nesting():
    code = "class A{void F(string a, Dictionary<string,int> b, MyType c){ if(true){ while(true){} } else if(false){} else if(true){} }}"
    f = methods("a.cs", code)["F"]
    assert (f["parameter_count"], f["nesting_depth"]) == (3, 2)
    assert methods("b.py", "class K:\n  def m(self, a, *, b=1): pass\n")["m"]["parameter_count"] == 2


def edges(files: dict[str, str]) -> set[tuple[str, str]]:
    return {(e["source"], e["target"]) for e in run(files)["dependency_graph"]["edges"]}


def test_csharp_dependencies_follow_used_types_not_unused_usings():
    assert edges({
        "ui/Form.cs": "using App.Data; using App.Core; namespace App.Ui; class Form{ Repo r; }",
        "data/Repo.cs": "namespace App.Data { class Repo{} class Other{} }",
        "core/Model.cs": "namespace App.Core; class Model{}",
    }) == {("ui/Form.cs", "data/Repo.cs")}


def test_dependencies_in_other_languages():
    assert edges({"p/a.py": "from .b import x\nfrom p import c\nimport os, p.d", "p/b.py": "x=1", "p/c.py": "y=1", "p/d.py": "z=1"}) == {
        ("p/a.py", "p/b.py"), ("p/a.py", "p/c.py"), ("p/a.py", "p/d.py")}
    assert edges({"src/a/x.ts": "import {y} from '../b/y'; import r from 'react';", "src/b/y.ts": "export const y=1"}) == {("src/a/x.ts", "src/b/y.ts")}
    assert edges({"src/m.c": '#include "../inc/u.h"\n#include <stdio.h>\nint a;', "inc/u.h": "int u;"}) == {("src/m.c", "inc/u.h")}
    assert edges({"a/A.java": "package a; import b.B; class A{ B b; C c; }", "b/B.java": "package b; class B{}", "a/C.java": "package a; class C{}"}) == {
        ("a/A.java", "b/B.java"), ("a/A.java", "a/C.java")}


def test_cycle_is_reported_once_and_closed():
    graph = run({"a.py": "import b", "b.py": "import c", "c.py": "import a"})["dependency_graph"]
    assert len(graph["cycles"]) == 1
    assert graph["cycles"][0][0] == graph["cycles"][0][-1]
    assert set(graph["cycles"][0]) == {"a.py", "b.py", "c.py"}


def test_dense_graph_cycles_finish_quickly():
    graph = GraphAnalyzer()
    names = [str(i) for i in range(40)]
    graph.load_edges(names, [(a, b) for a in names for b in names if a != b])
    assert len(graph.find_cycles()) == 1


def test_large_projects_are_grouped_by_folder():
    graph = run({f"mod{i % 3}/f{i}.py": "x = 1" for i in range(60)})["dependency_graph"]
    assert {n["id"] for n in graph["nodes"]} == {"mod0", "mod1", "mod2"}


@pytest.mark.parametrize(("complexity", "volume", "level"), [
    (1, 50_000, "low"), (10, 0, "low"), (10, 1001, "moderate"), (11, 0, "moderate"),
    (21, 0, "high"), (21, 1001, "critical"), (51, 0, "critical"),
])
def test_risk_follows_mccabe_bands(complexity, volume, level):
    assert calculate_risk_level(complexity, volume) == level


def test_inventory_and_warnings_are_honest():
    result = run({"a.cs": "class A{}", "b.sql": "SELECT 1", "README.md": "# x", "bad.cs": "class {{{"})
    support = {i["language"]: i["ast_supported"] for i in result["language_inventory"]}
    assert support == {"C#": True, "SQL": False}
    assert any("SQL" in w for w in result["warnings"])
    assert any("bad.cs" in w for w in result["warnings"])


def test_http_endpoint_and_health():
    from app.main import app, health
    paths = app.openapi()["paths"]
    assert "/api/v1/analyze" in paths
    assert health()["engine"] == "PolyMetric" and "C#" in health()["supported_languages"]
