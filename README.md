# ⚡ AlgoVision

> **Interactive Algorithm Learning & Analysis Platform**  
> Nesne Tabanlı Programlama (NTP) Dönem Projesi

AlgoVision; sıralama, arama, ağaç ve graf algoritmalarını etkileşimli biçimde görselleştiren, deneysel performanslarını (süre, karşılaştırma, yer değiştirme) ölçen ve yapay zekâ desteğiyle algoritmik düşünmeyi pekiştiren bir Windows masaüstü platformudur.

---

## 🌟 Temel Özellikler

- **Görsel Simülasyon Motoru:**
  - 6 Sıralama Algoritması: Bubble Sort, Selection Sort, Insertion Sort, Merge Sort, Quick Sort, Heap Sort
  - 2 Arama Algoritması: Linear Search, Binary Search (sıralı girdi doğrulamalı)
  - Ağaç & Graf Algoritmaları: Binary Search Tree (BST), BFS, Dijkstra En Kısa Yol
  - Adım adım yürütme: **Oynat**, **Duraklat**, **İleri Adım**, **Geri Adım (Undo)** ve **Dinamik Hız Ayarı**
  - Renk kodlamalı eleman takibi (Karşılaştırma, Yer değiştirme, Pivot seçimi, Sıralı elemanlar)
- **Performans & Karmaşıklık Laboratuvarı:**
  - UI ve veritabanı gecikmelerinden tamamen izole edilmiş saf çekirdek benchmark
  - Farklı veri dağılımları (Rastgele, Sıralı, Ters Sıralı, Neredeyse Sıralı, Az Tekil)
  - Çoklu veri boyutunda ($N = 100, 500, 1000, 2000, \dots$) karşılaştırmalı grafikler
  - Teorik Big O / Omega / Theta eğrileri ile deneysel sürelerin kıyaslanması
- **🤖 Yapay Zekâ Öğrenme Asistanı:**
  - Seçili algoritmanın çalışma mantığını ve döngülerini açıklama
  - Pseudocode satırlarını Türkçe adım adım yorumlama
  - Big O, Big Omega ve Big Theta hakkında interaktif soru-cevap
  - Mini quiz ve öğrenci çalışma önerileri üretme
  - Çevrimdışı dayanıklılık (Offline fallback) ve güvenli anahtar yönetimi
- **Veritabanı & Geçmiş Yönetimi:**
  - SQLite ve Entity Framework Core 8.0 Code-First
  - Kullanıcı yönetimi ve güvenli SHA-256 parola hash'leme
  - Simülasyonları, adımları ve performans ölçümlerini veritabanına kaydetme
- **Raporlama:**
  - Geçmiş simülasyonları ve benchmark sonuçlarını CSV/Excel ve biçimlendirilmiş metin raporu olarak dışa aktarma

---

## 🏗 Mimari ve Katmanlar (N-Tier Clean Architecture)

```
AlgoVision/
├── AlgoVision.sln
├── src/
│   ├── AlgoVision.Core/          # Entity sınıfları, interfaceler, enumlar, DTOlar, exceptionlar
│   ├── AlgoVision.Algorithms/    # Saf C# algoritma implementasyonları (UI/DB'den bağımsız)
│   ├── AlgoVision.Engine/        # Simülasyon motoru, PlaybackController, BenchmarkService
│   ├── AlgoVision.DataAccess/    # EF Core DbContext, SQLite, Fluent API, Generic Repository, UnitOfWork
│   ├── AlgoVision.Business/      # İş servisleri, doğrulama, kullanıcı ve algoritma yönetimi
│   ├── AlgoVision.AI/            # AI entegrasyonu, PromptBuilder, AIService, Offline fallback
│   ├── AlgoVision.Reporting/     # Excel/CSV ve Rapor çıktı üreticileri
│   └── AlgoVision.UI/            # Windows Forms & DevExpress uyumlu UI, VisualizerCanvas
├── tests/
│   ├── AlgoVision.Algorithms.Tests/
│   ├── AlgoVision.Engine.Tests/
│   └── AlgoVision.Business.Tests/
└── docs/
    ├── DatabaseDiagram/          # SQLite ER diyagramı
    ├── UML/                      # Mimari ve sınıf diyagramları
    └── ProjectReport/            # Detaylı proje raporu
```

---

## 🚀 Kurulum ve Çalıştırma

### Gereksinimler
- **.NET 8.0 SDK** veya üzeri
- **Visual Studio 2022 / 2026** (Windows Forms ve .NET masaüstü geliştirme paketi ile)
- (Opsiyonel) DevExpress WinForms kontrolleri

### Çalıştırma Adımları
1. Projeyi Visual Studio ile açın:
   ```bash
   start AlgoVision.sln
   ```
2. veya komut satırından derleyip çalıştırın:
   ```bash
   dotnet build
   dotnet run --project src/AlgoVision.UI
   ```
3. Veritabanı (`algovision.db`), ilk çalıştırmada otomatik olarak oluşturulur ve başlangıç algoritma kataloğu ile örnek kullanıcı (`admin` / `Admin123!`) seed edilir.

---

## 🧪 Testleri Çalıştırma
```bash
dotnet test
```

---

## 🔒 Güvenlik Notu
AI API anahtarınızı kaynak koduna yazmayınız. Ortam değişkeni olarak tanımlayabilirsiniz:
```powershell
$env:ALGOVISION_AI_KEY="your-api-key-here"
```
Anahtar tanımlanmadığında dahi yerel eğitim asistanı otomatik olarak devrede kalır.
