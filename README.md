# AlgoVision — AI-Powered Software Engineering Learning, Analysis and Design Platform

Birleşik Gereksinim, Ürün Vizyonu, Mimari ve Geliştirme Dokümanı (16 Aralık 2026) doğrultusunda sıfırdan yapılandırılmış modüler .NET 9 / DevExpress WinForms 26.1 platformu. Kod analizi, alt modül olarak gelen PolyMetric (Python, FastAPI, Tree-sitter) ile yapılır.

## Modüller
- **Algorithm Lab:** 21 algoritma (6 sıralama, 2 arama, 6 BST ekleme/arama/silme/dolaşma, 7 graf), adım adım ileri/geri (snapshot undo) simülasyon, izole benchmark ve teorik/deneysel karşılaştırma.
- **Idea-to-Architecture:** Doğal dildeki proje fikrinden gereksinim ve belirsizlik çıkarımı, gerekçeli algoritma/veri yapısı/desen önerileri, çoklu mimari alternatifleri, API taslağı ve Mermaid UML diyagramları.
- **Repository Intelligence:** Public GitHub deposu, ZIP veya yerel klasör üzerinden güvenli statik analiz; dil envanteri, McCabe/Halstead metrikleri, döngüsel bağımlılık grafiği (`DiagramControl`), riskli fonksiyon sıralaması, SOLID/desen/güvenlik bulguları (ayrı Severity & Confidence) ve bulgudan tek tıkla AI açıklaması. AST desteği: C#, Java, Python, JavaScript, TypeScript, C, C++.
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
│   └── PolyMetric/        # analiz servisi; ayrıntı: CONTRACT.md
├── samples/               # internetsiz demo için örnek projeler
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

## Kurulum
Gerekenler: Windows, .NET 9 SDK, DevExpress WinForms 26.1 (lisans veya deneme sürümü) ve Python (3.15 ile denendi).

```powershell
powershell -ExecutionPolicy Bypass -File services/PolyMetric/setup.ps1   # bir kez, internet gerekir
dotnet run --project src/AlgoVision.UI
```

PolyMetric'i AlgoVision kendisi başlatır ve kapatır. Kurulu değilse yerel, daha yaklaşık bir analiz kullanılır ve ekranda bu belirtilir.

### Kurulum dosyası (setup)
`installer/Output/AlgoVision_Setup.exe` dosyasını üretir (Inno Setup 6 gerekir). .NET ve Python pakete dahildir; API anahtarı ve veritabanı dahil edilmez.

```powershell
powershell -ExecutionPolicy Bypass -File installer/build.ps1
```

## Testler
```powershell
dotnet test AlgoVision.sln
cd services/PolyMetric/backend; ../.venv/Scripts/python -m pytest
```

İlk girişte otomatik oluşturulan demo hesabı: `admin` / `Admin123!`

## Güvenlik ve Yapılandırma
- AI anahtarları kaynak koduna yazılmaz; `ALGOVISION_AI_KEY`, `GEMINI_API_KEY`, `OPENAI_API_KEY` ortam değişkenlerinden veya `.gitignore` altındaki `appsettings.Local.json` dosyasından okunur.
- PolyMetric'i kendiniz çalıştırıyorsanız adresini `ALGOVISION_POLYMETRIC_URL` ortam değişkeniyle verin.
- AI'a kaynak kod gönderilmez; yalnızca sorunuz, sohbet geçmişi ve bulgunun ölçümleri ile konumu gider.

## Emek
PolyMetric 5 kişilik bir ekip projesidir; ayrıntı için [services/PolyMetric/README.md](services/PolyMetric/README.md).
