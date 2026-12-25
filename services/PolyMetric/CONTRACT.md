# PolyMetric Analysis Service Contract (`services/PolyMetric`)

Bu klasör, AlgoVision Birleşik Mimari Dokümanı Bölüm 6 ve Bölüm 7 doğrultusunda **bağımsız Python/FastAPI/Pydantic/Tree-sitter analiz motoru** olan `PolyMetric` servisini barındırır.

## Entegrasyon Yöntemi
- AlgoVision (.NET), `AlgoVision.Analysis.Contracts` katmanı üzerinden HTTP/JSON sözleşmesiyle PolyMetric'e bağlanır.
- Varsayılan servis adresi: `http://127.0.0.1:8000` (yapılandırılabilir: `ALGOVISION_POLYMETRIC_URL`).
- PolyMetric erişilebilir olmadığında AlgoVision deterministik yerel C# analiz yedek motorunu (Roslyn/yapısal regex + metrik + kural motoru) devreye sokar ve hangi motorun kullanıldığını açıkça raporlar.

## Beklenen Endpoint'ler
1. `GET /health` -> `{ "status": "ok", "engine": "PolyMetric", "version": "...", "supported_languages": [...] }`
2. `POST /api/v1/analyze`
   - Request JSON (`AnalysisRequest`):
     - `source_type`: `"zip"` | `"github_public"` | `"local_directory"`
     - `source_location`: repo URL veya dosya yolu
     - `max_file_size_bytes`: güvenlik sınırı (kod çalıştırılmaz)
     - `include_ast`, `include_metrics`, `include_dependency_graph`, `include_security`
   - Response JSON (`AnalysisResponse`):
     - `analysis_id`, `status`, `engine_version`
     - `language_inventory`: dil bazlı dosya/satır sayıları ve destek matrisi (`ast_supported`, `metrics_supported`, `dependency_supported`, `security_supported`)
     - `metrics`: dosya/metot bazlı McCabe, Halstead ve hotspot ölçümleri
     - `dependency_graph`: düğümler (`nodes`), kenarlar (`edges`), döngüsel bağımlılıklar (`cycles`)
     - `findings`: ortak `Finding` veri modeli (`finding_id`, `category`, `location`, `evidence`, `severity`, `confidence`, `recommendation`, `tradeoffs`)
     - `warnings`: sınırlamalar ve atlanan dosyalar

Mevcut PolyMetric kaynak kodunuzu veya ZIP içeriğini bu klasör altına yerleştirip `uvicorn` ile çalıştırdığınızda AlgoVision doğrudan bağlanacaktır.
