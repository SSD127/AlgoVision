"""
dependency_resolver.py — Import kayıtlarını proje içindeki dosyalara çözer

Her dilin import'u farklı bir şeyi gösterir:
  - Python           : modül yolu (göreli import dahil)
  - JavaScript/TS    : göreli dosya yolu
  - C/C++            : başlık dosyası yolu
  - C#/Java          : isim uzayı. `using X;` hangi dosyanın kullanıldığını söylemez; bu yüzden
                       görünür isim uzaylarındaki türlerden dosyada adı geçenlerin tanımlandığı
                       dosyalara kenar çizilir. Kullanılmayan `using` kenar üretmez.

Sınır: tür bilgisi derleyiciden değil isim eşleşmesinden gelir. Bir özellik, görünür bir türle
aynı adı taşıyorsa fazladan kenar oluşabilir; C# uzantı metotları kenar üretmez.
"""

from __future__ import annotations

import posixpath
import re
from collections import defaultdict

_JS_EXTENSIONS = (".js", ".jsx", ".ts", ".tsx")


def resolve_dependencies(parsed_files: list[dict]) -> list[tuple[str, str]]:
    """Tekrarsız ve sıralı (kaynak, hedef) dosya çiftlerini döndürür."""
    index = _FileIndex(pf["file_path"] for pf in parsed_files)
    types = _TypeIndex(parsed_files)
    edges: set[tuple[str, str]] = set()
    for pf in parsed_files:
        source, language = pf["file_path"], pf.get("language", "")
        if language in {"csharp", "java"}:
            targets = types.targets(pf)
        else:
            targets = set()
            for imp in pf.get("imports", []):
                if language == "python":
                    targets |= _python_targets(index, source, imp.get("raw_text", ""))
                elif language in {"javascript", "typescript"}:
                    targets |= _script_targets(index, source, imp.get("module", ""))
                elif language in {"c", "cpp"}:
                    targets |= _include_targets(index, source, imp.get("module", ""))
        edges |= {(source, target) for target in targets if target != source}
    return sorted(edges)


class _FileIndex:
    def __init__(self, paths) -> None:
        self.paths = set(paths)
        self._by_name: dict[str, list[str]] = defaultdict(list)
        for path in sorted(self.paths):
            self._by_name[posixpath.basename(path)].append(path)

    def find(self, candidate: str, source: str) -> str | None:
        """Tam yolu, yoksa bu yolla biten dosyalardan kaynağa en yakın olanı döndürür."""
        if candidate in self.paths:
            return candidate
        matches = [p for p in self._by_name.get(posixpath.basename(candidate), []) if p.endswith("/" + candidate)]
        return max(matches, key=lambda p: len(posixpath.commonprefix([p, source])), default=None)


def _python_targets(index: _FileIndex, source: str, raw_text: str) -> set[str]:
    text = re.sub(r"#[^\n]*", "", raw_text).replace("\\\n", " ")
    match = re.match(r"\s*from\s+(\.*)\s*([\w.]*)\s+import\s+(.*)", text, re.DOTALL)
    if match:
        dots, module, names_text = match.groups()
        base = module.replace(".", "/")
        if dots:
            folder = posixpath.dirname(source)
            for _ in range(len(dots) - 1):
                folder = posixpath.dirname(folder)
            base = posixpath.join(folder, base).rstrip("/")
        names = [part.split(" as ")[0].strip() for part in names_text.strip("() \n,").split(",")]
        found = set()
        for name in names:
            # `from paket import modul` alt modülü, aksi halde modülün kendisini gösterir
            target = _python_module(index, f"{base}/{name}" if base else name, source) or _python_module(index, base, source)
            if target:
                found.add(target)
        return found
    modules = re.sub(r"^\s*import\s+", "", text).split(",")
    targets = (_python_module(index, m.split(" as ")[0].strip().replace(".", "/"), source) for m in modules)
    return {target for target in targets if target}


def _python_module(index: _FileIndex, path: str, source: str) -> str | None:
    if not path:
        return None
    return index.find(f"{path}.py", source) or index.find(f"{path}/__init__.py", source)


def _script_targets(index: _FileIndex, source: str, module: str) -> set[str]:
    if not module.startswith("."):
        return set()  # paket adı; proje dosyası değil
    base = posixpath.normpath(posixpath.join(posixpath.dirname(source), module))
    stem = re.sub(r"\.jsx?$", "", base)  # TypeScript'te `./x.js`, x.ts dosyasını gösterebilir
    candidates = [base, *(stem + ext for ext in _JS_EXTENSIONS), *(f"{base}/index{ext}" for ext in _JS_EXTENSIONS)]
    return next(({c} for c in candidates if c in index.paths), set())


def _include_targets(index: _FileIndex, source: str, module: str) -> set[str]:
    local = posixpath.normpath(posixpath.join(posixpath.dirname(source), module))
    target = index.find(local, source) or index.find(posixpath.normpath(module), source)
    return {target} if target else set()


class _TypeIndex:
    def __init__(self, parsed_files: list[dict]) -> None:
        # (dil, isim uzayı) -> tür adı -> tanımlandığı dosyalar
        self._types: dict[tuple[str, str], dict[str, set[str]]] = defaultdict(lambda: defaultdict(set))
        self._global_usings: set[str] = set()
        for pf in parsed_files:
            for namespace, names in pf.get("namespaces", {}).items():
                for name in names:
                    self._types[(pf["language"], namespace)][name].add(pf["file_path"])
            if pf.get("language") == "csharp":
                self._global_usings |= {
                    i["module"] for i in pf.get("imports", []) if i.get("raw_text", "").startswith("global")
                }

    def targets(self, pf: dict) -> set[str]:
        language = pf["language"]
        modules = {i["module"] for i in pf.get("imports", [])}
        if language == "csharp":
            modules |= self._global_usings
        visible: set[str] = set(pf.get("namespaces", {}))
        if language == "csharp":
            # Üst isim uzayları da otomatik görünür
            for namespace in list(visible):
                parts = namespace.split(".")
                visible |= {".".join(parts[:i]) for i in range(1, len(parts))}
        for module in modules:
            module = module.removesuffix(".*")
            visible.add(module)

        references = set(pf.get("type_references", []))
        found: set[str] = set()
        for namespace in visible:
            types = self._types.get((language, namespace))
            if types:
                for name in references & types.keys():
                    found |= types[name]
        for module in modules:
            # `import a.b.Tur`, `using static A.B.Tur`, `using Ad = A.B.Tur`
            namespace, _, name = module.rpartition(".")
            found |= self._types.get((language, namespace), {}).get(name, set())
        # Aynı adlı tür bu dosyada da tanımlıysa (partial) kendine kenar çağıran tarafından elenir
        return found
