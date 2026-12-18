# ⚡ AlgoVision

> **Interactive Algorithm Learning & Analysis Platform**  
> Nesne Tabanlı Programlama (NTP) Dönem Projesi

AlgoVision; algoritmaları adım adım incelemek, deneysel performans ölçmek ve yapay zekâ desteğiyle algoritmik düşünmeyi pekiştirmek için geliştirilen bir Windows masaüstü platformudur. Mevcut simülasyon ekranı sıralama ve arama algoritmalarını görselleştirir; BST, BFS ve Dijkstra algoritmaları çekirdek algoritma kütüphanesinde yer alır.

> **Geliştirme durumu:** DevExpress entegrasyonu sonraki aşamaya bırakılmıştır. Mevcut ekranlar standart Windows Forms kontrollerini kullanır.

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
  - Kayıt, giriş ve profil düzenleme; parolalar rastgele tuzlu PBKDF2-SHA256 ile saklanır
  - Kullanıcıya bağlı simülasyon, adım, performans, veri kümesi ve AI sohbet geçmişi
- **Raporlama:**
  - Seçili simülasyonun adımlarını CSV ve PDF olarak dışa aktarma; geçmiş simülasyonları yeniden oynatma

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
│   └── AlgoVision.UI/            # Windows Forms arayüzü, VisualizerCanvas (DevExpress sonraki aşama)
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
- DevExpress WinForms kontrolleri (sonraki geliştirme aşamasında entegre edilecek)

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
3. Veritabanı (`algovision.db`), ilk çalıştırmada otomatik oluşturulur. Örnek hesap: `admin` / `Admin123!`. İlk açılışta giriş veya yeni hesap oluşturma ekranı gelir. Demo parolasını profil ekranından değiştirebilirsiniz.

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
Anahtar tanımlanmadığında yerel eğitim asistanı devrede kalır. İlk kurulumdaki demo hesabı ders ve geliştirme amaçlıdır; gerçek dağıtım öncesi parola değişikliği ve hesap yapılandırması yapılmalıdır.
