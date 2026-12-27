# AlgoVision — AI-Powered Software Engineering Learning, Analysis and Design Platform

Birleşik Gereksinim, Ürün Vizyonu, Mimari ve Geliştirme Dokümanı (16 Aralık 2026) doğrultusunda sıfırdan yapılandırılmış modüler .NET 8 / DevExpress WinForms 26.1 + PolyMetric entegrasyon platformu.

## Modüller
- **Algorithm Lab:** 21 algoritma (6 sıralama, 2 arama, 6 BST ekleme/arama/silme/dolaşma, 7 graf), adım adım ileri/geri (snapshot undo) simülasyon, izole benchmark ve teorik/deneysel karşılaştırma.
- **Idea-to-Architecture:** Doğal dildeki proje fikrinden gereksinim ve belirsizlik çıkarımı, gerekçeli algoritma/veri yapısı/desen önerileri, çoklu mimari alternatifleri, API taslağı ve Mermaid UML diyagramları.
- **Repository Intelligence:** Public GitHub deposu, ZIP veya yerel klasör üzerinden güvenli statik analiz; dil envanteri, McCabe/Halstead metrikleri, döngüsel bağımlılık grafiği (`DiagramControl`), SOLID/desen/güvenlik bulguları (ayrı Severity & Confidence).
- **Engineering Advisor:** Kanıta dayalı etkileşimli AI danışmanı (Gemini / OpenAI / Çevrimdışı yedek motor).
- **Reporting:** DevExpress `XtraReport` / `DocumentViewer` önizleme, PDF, CSV/Excel ve HTML dışa aktarma.

## Proje Yapısı
```text
AlgoVision/
├── AlgoVision.sln
├── src/
│   ├── AlgoVision.UI/
│   ├── AlgoVision.Application/
│   ├── AlgoVision.Core/
│   ├── AlgoVision.Algorithms/
│   ├── AlgoVision.Engine/
│   ├── AlgoVision.Business/
│   ├── AlgoVision.DataAccess/
│   ├── AlgoVision.Analysis.Contracts/
│   ├── AlgoVision.AI/
│   └── AlgoVision.Reporting/
├── services/
│   └── PolyMetric/
├── tests/
│   ├── Algorithms.Tests/
│   ├── Engine.Tests/
│   ├── Business.Tests/
│   └── Analysis.Tests/
└── docs/
    ├── DatabaseDiagram/
    ├── UML/
    ├── Screenshots/
    └── ProjectReport/
```

## Çalıştırma ve Testler
```powershell
dotnet build AlgoVision.sln
dotnet test AlgoVision.sln
dotnet run --project src/AlgoVision.UI
```

İlk girişte otomatik oluşturulan demo hesabı: `admin` / `Admin123!`

## Güvenlik ve Yapılandırma
- AI anahtarları kaynak koduna yazılmaz; `ALGOVISION_AI_KEY`, `GEMINI_API_KEY`, `OPENAI_API_KEY` ortam değişkenlerinden veya `.gitignore` altındaki `appsettings.Local.json` dosyasından okunur.
- PolyMetric adresi için `ALGOVISION_POLYMETRIC_URL` ortam değişkeni kullanılabilir (varsayılan `http://127.0.0.1:8000`).
