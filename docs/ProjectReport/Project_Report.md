# AlgoVision - Proje Raporu

**Ders:** Nesne Tabanlı Programlama (NTP) Dönem Projesi  
**Proje Adı:** AlgoVision - Interactive Algorithm Learning & Analysis Platform  
**Platform:** C# / .NET 8 / Windows Forms (DevExpress entegrasyonu sonraki geliştirme aşamasında)
**Tarih:** 2026-11-07  

---

## 1. Özet ve Projenin Amacı
**AlgoVision**, bilgisayar bilimleri ve yazılım mühendisliği öğrencilerinin algoritmaların çalışma prensiplerini ezberlemek yerine görsel ve deneysel olarak kavramalarını sağlayan kapsamlı bir masaüstü öğrenme platformudur.

Kullanıcılar; sıralama (Bubble, Selection, Insertion, Merge, Quick, Heap), arama (Linear, Binary), ağaç (BST) ve graf (BFS, Dijkstra) algoritmalarını adım adım izleyebilir; animasyonları duraklatıp geri ve ileri alabilir; farklı veri boyutları ve dağılımlarında deneysel benchmark testleri gerçekleştirebilir ve entegre yapay zekâ asistanı ile interaktif soru-cevap yapabilirler.

---

## 2. Kullanılan Teknolojiler
- **Programlama Dili:** C# 12 / .NET 8.0
- **Arayüz (UI):** Windows Forms kontrolleri ve özel GDI+ DoubleBuffered çizim motoru
- **Veritabanı / ORM:** SQLite, Entity Framework Core 8.0 Code-First
- **Tasarım Mimarisi:** Katmanlı Mimari (N-Tier Clean Architecture)
- **Tasarım Desenleri:** Strategy, Repository, Unit of Work, Factory, Dependency Injection
- **Yapay Zekâ (AI):** Provider-Agnostic LLM Servis Mimarisi (Google Gemini API & Akıllı Çevrimdışı Bilgi Motoru)
- **Test:** xUnit Test Framework
- **Raporlama:** CSV / Excel & Biçimlendirilmiş Metin / PDF Dışa Aktarımı

---

## 3. Katmanlı Mimari Yapısı
Çözüm, tek bir Visual Studio Solution altında 8 çekirdek proje ve 3 test projesinden oluşmaktadır:

1. **`AlgoVision.Core`:** Bağımsız temel katman. Entity sınıfları, enum'lar, interface sözleşmeleri, DTO'lar, generic yapılar ve custom exception'lar.
2. **`AlgoVision.Algorithms`:** Algoritmaların saf C# OOP uygulamaları. Arayüz ve veritabanı bağımlılığı barındırmaz.
3. **`AlgoVision.Engine`:** Simülasyon motoru, durum anlık görüntüsü (snapshot) yönetimi, PlaybackController (oynat, duraklat, adım geri/ileri, hız), BenchmarkService ve ComplexityAnalyzer.
4. **`AlgoVision.DataAccess`:** EF Core DbContext, Fluent API yapılandırmaları, Generic Repository ve UnitOfWork.
5. **`AlgoVision.Business`:** İş mantığı servisleri (AuthenticationService, AlgorithmService, ComparisonService), kurallar ve doğrulama.
6. **`AlgoVision.AI`:** AI entegrasyonu, PromptBuilder, AIService, API anahtarı güvenliği ve çevrimdışı fallback mekanizması.
7. **`AlgoVision.Reporting`:** Simülasyon ve benchmark sonuçlarını Excel (CSV) ve rapor formatında dışa aktarma servisleri.
8. **`AlgoVision.UI`:** Windows Forms görsel bileşenleri, dashboard ve etkileşimli ekranlar. DevExpress entegrasyonu sonraki geliştirme aşamasındadır.
9. **`Tests`:** xUnit ile algoritmalar, oynatma motoru ve servisler için kapsamlı birim testleri.

---

## 4. Kullanılan OOP İlkeleri
- **Kapsülleme (Encapsulation):** `PlaybackController`, `OperationCounter`, `User` sınıflarında iç durumların private tutulması, yalnızca kontrollü metot ve property'lerle dışarı açılması.
- **Kalıtım (Inheritance):** `AlgorithmBase` -> `SortingAlgorithmBase` / `SearchingAlgorithmBase` -> Somut algoritma sınıfları (`QuickSort`, `MergeSort` vb.).
- **Çok Biçimlilik (Polymorphism):** `IAlgorithm` arayüzü sayesinde tüm algoritmaların tek bir tip üzerinden dinamik çalıştırılabilmesi.
- **Arayüzler (Interfaces):** `IAlgorithm`, `IRepository<T>`, `IUnitOfWork`, `IAssistantService`, `IReportExporter`.
- **Soyut Sınıflar (Abstract Classes):** `BaseEntity`, `AlgorithmBase`, `SortingAlgorithmBase`.
- **Generic Yapılar:** `TreeNode<T>`, `Graph<T>`, `Vertex<T>`, `Edge<T>`, `IRepository<T>`.

---

## 5. Simülasyon ve Geri Alma (Undo) Mantığı
Simülasyon motoru, geri adım alma özelliğini sadece sayaçları azaltarak değil, her adımda dizinin ve işaretlerin tam durum anlık görüntüsünü (`SimulationStep.StateData`) saklayarak gerçekleştirir. Böylece kullanıcı istediği zaman önceki adımlara eksiksiz biçimde geri dönebilir.

---

## 6. Güvenlik ve Yapay Zekâ Dayanıklılığı
- Şifreler rastgele tuz ile PBKDF2-SHA256 kullanılarak saklanır; eski SHA-256 kayıtları başarılı girişte güncellenir.
- AI API anahtarları kaynak koda veya GitHub'a gömülmez; yerel yapılandırma veya ortam değişkenlerinden okunur.
- İnternet kesintisi veya API kotası aşımı durumunda uygulama çökmez; built-in yerel eğitim asistanı otomatik devreye girer.
