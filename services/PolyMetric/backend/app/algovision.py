"""
algovision.py — AlgoVision sözleşmesi: POST /api/v1/analyze

Dosya içeriklerini AlgoVision gönderir; klasör, ZIP ve GitHub kaynakları orada güvenlik
denetiminden geçirilip okunur. Bu servis diske veya ağa erişmez ve kodu çalıştırmaz.
Yanıt alanları AlgoVision.Analysis.Contracts içindeki AnalysisResponse ile aynıdır.
"""

from __future__ import annotations

import posixpath
import sys
from collections import Counter, defaultdict

from fastapi import APIRouter
from pydantic import BaseModel, Field

from app.core.graph_engine import GraphAnalyzer
from app.core.orchestrator import _mccabe, function_volume, run_parser
from app.core.risk import calculate_risk_level
from app.services.github_pipeline import SUPPORTED_EXTENSIONS

ENGINE_VERSION = "1.1.0"

LANGUAGE_NAMES = {
    "python": "Python", "java": "Java", "javascript": "JavaScript", "typescript": "TypeScript",
    "tsx": "TypeScript", "c": "C", "cpp": "C++", "csharp": "C#",
}
# Envantere giren ama ayrıştırılamayan kaynak dilleri
_UNPARSED_LANGUAGES = {".go": "Go", ".sql": "SQL"}

# Grafikte okunabilir kalan en fazla düğüm sayısı
MAX_GRAPH_NODES = 20

# Ağaç gezintileri özyinelemelidir; uzun ifade zincirleri varsayılan sınırı aşabilir
sys.setrecursionlimit(max(sys.getrecursionlimit(), 5000))

router = APIRouter()


class SourceFile(BaseModel):
    path: str
    content: str


class AlgoVisionRequest(BaseModel):
    source_type: str = "local_directory"
    source_location: str = ""
    files: list[SourceFile] = Field(max_length=2000)


@router.post("/api/v1/analyze")
def analyze(body: AlgoVisionRequest) -> dict:
    sources, inventory, unparsed = [], defaultdict(lambda: [0, 0]), Counter()
    for file in body.files:
        extension = posixpath.splitext(file.path)[1].lower()
        language = SUPPORTED_EXTENSIONS.get(extension)
        name = LANGUAGE_NAMES.get(language) or _UNPARSED_LANGUAGES.get(extension)
        if name is None:
            continue  # belge ve yapılandırma dosyaları
        inventory[name][0] += 1
        inventory[name][1] += len(file.content.splitlines())
        if language is None:
            unparsed[name] += 1
        else:
            sources.append({"path": file.path, "language": language, "content": file.content.removeprefix("\ufeff")})

    parsed, skipped = run_parser(sources)
    files = [_file_summary(pf) for pf in parsed]
    methods = [m for f in files for m in f["methods"]]

    warnings = [f"{name}: {count} dosya yalnızca sayıldı, bu dil için ayrıştırıcı yok." for name, count in unparsed.items()]
    warnings += [f"Ayrıştırılamadığı için atlandı: {s['path']} ({s['error']})" for s in skipped]
    broken = [pf["file_path"] for pf in parsed if pf.get("has_syntax_error")]
    if broken:
        warnings.append(
            f"{len(broken)} dosyada ayrıştırıcının tanımadığı söz dizimi var; bu dosyaların ölçümleri eksik olabilir: "
            + ", ".join(broken[:3]) + (" ..." if len(broken) > 3 else "")
        )

    return {
        "status": "completed",
        "engine_version": f"PolyMetric-{ENGINE_VERSION} (Tree-sitter AST)",
        "language_inventory": [
            {
                "language": name, "file_count": count, "line_count": lines,
                "ast_supported": name not in unparsed, "metrics_supported": name not in unparsed,
                "dependency_supported": name not in unparsed, "security_supported": True,
            }
            for name, (count, lines) in sorted(inventory.items(), key=lambda kv: -kv[1][1])
        ],
        "files": files,
        "metrics": {
            "total_files": sum(count for count, _ in inventory.values()),
            "total_lines": sum(lines for _, lines in inventory.values()),
            "average_cyclomatic_complexity": _average([m["cyclomatic_complexity"] for m in methods]),
            "max_cyclomatic_complexity": max((m["cyclomatic_complexity"] for m in methods), default=0),
            "average_halstead_volume": _average([m["halstead_volume"] for m in methods]),
            "hotspot_files": [f["file_path"] for f in sorted(files, key=lambda f: -f["hotspot_score"])[:5]],
        },
        "dependency_graph": _module_graph(parsed),
        "findings": [],
        "warnings": warnings,
    }


def _average(values: list[float]) -> float:
    return round(sum(values) / len(values), 2) if values else 0.0


def _file_summary(pf: dict) -> dict:
    methods = []
    for fn in sorted(pf["functions"], key=lambda f: f["location"]["start_line"]):
        class_name, _, name = fn["qualified_name"].rpartition(".")
        complexity, volume = _mccabe(fn["branch_count"], fn["loop_count"]), function_volume(fn)
        start, end = fn["location"]["start_line"], fn["location"]["end_line"]
        methods.append({
            "name": name, "class_name": class_name or None, "start_line": start, "end_line": end,
            "line_count": end - start + 1, "cyclomatic_complexity": complexity,
            "nesting_depth": fn["nesting_depth"], "parameter_count": fn["parameter_count"],
            "halstead_volume": round(volume, 1), "risk_level": calculate_risk_level(complexity, volume),
        })
    total = sum(m["cyclomatic_complexity"] for m in methods)
    return {
        "file_path": pf["file_path"], "language": LANGUAGE_NAMES[pf["language"]],
        "line_count": pf["summary"]["loc_total"],
        "classes": [c["name"] for c in sorted(pf["classes"], key=lambda c: c["location"]["start_line"])],
        "methods": methods,
        "imports": sorted({i["module"] for i in pf["imports"]}),
        "cyclomatic_complexity": total,
        "halstead_volume": round(sum(m["halstead_volume"] for m in methods), 1),
        # Dosyayı öne çıkaran şey toplam karmaşıklığı ve en karmaşık fonksiyonudur
        "hotspot_score": float(total + 2 * max((m["cyclomatic_complexity"] for m in methods), default=0)),
    }


# ---------------------------------------------------------------------------
# Modül grafiği: dosya kenarları, okunabilir sayıda düğüm kalacak şekilde klasörlere toplanır
# ---------------------------------------------------------------------------

def _module_graph(parsed: list[dict]) -> dict:
    # Boş dosyalar (ör. __init__.py) grafikte bilgi taşımaz
    parsed = [pf for pf in parsed if pf["summary"]["loc_code"] > 0]
    paths = [pf["file_path"] for pf in parsed]
    group_of = _choose_groups(paths)
    modules = GraphAnalyzer()
    file_graph = GraphAnalyzer()
    file_graph.build_graph(parsed)
    weights: Counter = Counter()
    for edge in file_graph.get_serializable_data()["edges"]:
        source, target = group_of[edge["source_path"]], group_of[edge["target_path"]]
        if source != target:
            weights[(source, target)] += 1
    names = sorted(set(group_of.values()))
    modules.load_edges(names, weights)
    data = modules.get_serializable_data()
    labels = _labels(names)
    return {
        "nodes": [
            {"id": n["id"], "label": labels[n["id"]], "layer": _layer(n["id"]),
             "coupling_in": n["in_degree"], "coupling_out": n["out_degree"]}
            for n in data["nodes"]
        ],
        "edges": [
            {"source": s, "target": t, "relation_type": f"{count} dosya bağı"}
            for (s, t), count in sorted(weights.items())
        ],
        "cycles": [[*c["nodes"], c["nodes"][0]] for c in data["cycles"]],
    }


def _choose_groups(paths: list[str]) -> dict[str, str]:
    """Düğüm sayısını MAX_GRAPH_NODES altında tutan en ayrıntılı klasör düzeyini seçer."""
    if len(paths) <= MAX_GRAPH_NODES:
        return {p: p for p in paths}
    best = {p: "(kök)" for p in paths}
    for depth in range(1, 8):
        groups = {p: "/".join(p.split("/")[:-1][:depth]) or "(kök)" for p in paths}
        if len(set(groups.values())) > MAX_GRAPH_NODES:
            break
        best = groups
    return best


def _labels(names: list[str]) -> dict[str, str]:
    """Son yol parçasını kullanır; aynı ad iki kez geçiyorsa üst klasörü de ekler."""
    short = {n: n.rsplit("/", 1)[-1] for n in names}
    repeated = Counter(short.values())
    return {n: "/".join(n.split("/")[-2:]) if repeated[short[n]] > 1 else short[n] for n in names}


_LAYERS = (
    ("Tests", ("test", "tests")),
    ("Presentation", ("ui", "forms", "views", "frontend", "usercontrols", "controllers", "dashboard")),
    ("DataAccess", ("dataaccess", "repositories", "repository", "dal", "storage", "persistence", "database")),
    ("Application", ("application", "usecases", "orchestration", "orchestrator")),
    ("Business", ("business", "services", "service")),
    ("Algorithms", ("algorithms",)),
    ("Engine", ("engine",)),
    ("AI", ("ai",)),
    ("Core", ("core", "domain", "contracts", "schemas", "models")),
)


def _layer(module: str) -> str:
    """En içteki klasörden başlayarak ad parçalarına bakar; `main` içindeki `ai` gibi rastlantılar sayılmaz."""
    stem, extension = posixpath.splitext(module)
    for segment in reversed((stem if extension.lower() in SUPPORTED_EXTENSIONS else module).lower().split("/")):
        words = set(segment.replace("-", ".").replace("_", ".").split("."))
        for layer, keywords in _LAYERS:
            if words & set(keywords):
                return layer
    return "Module"
