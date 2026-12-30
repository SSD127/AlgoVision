<p align="center">
  <img src="docs/readme/baslik.svg" width="100%" alt="AlgoVision: yazılım mühendisliği öğrenme, analiz ve tasarım platformu">
</p>

<p align="center">
  <img src="https://img.shields.io/badge/.NET_9-8FA8E8?style=for-the-badge&labelColor=8FA8E8" alt=".NET 9">
  <img src="https://img.shields.io/badge/C%23-B9A5E2?style=for-the-badge" alt="C#">
  <img src="https://img.shields.io/badge/DevExpress_26.1-E8AA8C?style=for-the-badge" alt="DevExpress WinForms 26.1">
  <img src="https://img.shields.io/badge/SQLite-86C5DE?style=for-the-badge&logo=sqlite&logoColor=1E2333" alt="SQLite">
  <img src="https://img.shields.io/badge/Python-E6C78A?style=for-the-badge&logo=python&logoColor=1E2333" alt="Python">
  <img src="https://img.shields.io/badge/FastAPI-8CCFB0?style=for-the-badge&logo=fastapi&logoColor=1E2333" alt="FastAPI">
</p>

<p align="center">
  <a href="#simülasyon">Simülasyon</a> ·
  <a href="#kod-analizi">Kod analizi</a> ·
  <a href="#diğer-modüller">Diğer modüller</a> ·
  <a href="#kurulum">Kurulum</a> ·
  <a href="docs/ProjectReport/AlgoVision_Rapor.pdf">Proje raporu (PDF)</a>
</p>

**AlgoVision** üç soruya tek uygulamada cevap arar: *Bu algoritma nasıl çalışıyor? Bu fikri hangi mimariyle kurmalıyım? Yazdığım kod ne kadar iyi?*

## Simülasyon

21 algoritmayı kendi verinizle adım adım izleyin; durdurun, geri alın, hızını değiştirin.

<p align="center">
  <img src="docs/readme/simulasyon.gif" width="850" alt="Bubble Sort simülasyonu: çubuklar kayarak yer değiştiriyor">
</p>

| Tür | Algoritmalar |
|---|---|
| Sıralama | Bubble, Selection, Insertion, Merge, Quick, Heap |
| Arama | Linear, Binary |
| İkili arama ağacı | Ekleme, arama, silme, Inorder, Preorder, Postorder |
| Graf | BFS, DFS, Dijkstra, Bellman-Ford, Floyd-Warshall, Prim, Kruskal |

## Kod analizi

Yerel bir klasörü, ZIP dosyasını veya herkese açık bir GitHub deposunu inceler. Her bulgu dosyası, satırı ve ölçülen değeriyle birlikte gelir. İncelenen kod hiçbir zaman çalıştırılmaz.

<p align="center">
  <img src="docs/readme/kod_analizi.gif" width="850" alt="Örnek projenin analizi: bulgular, riskli fonksiyonlar ve bağımlılık grafiği">
</p>

- **Ölçümler:** McCabe karmaşıklığı, Halstead hacmi, iç içe geçme derinliği ve kalite skoru
- **Bulgular:** Döngüsel bağımlılık, katman ihlali, büyük sınıf, uzun parametre listesi, SQL birleştirme riski
- **Diller:** C#, Java, Python, JavaScript, TypeScript, C, C++
- **Tek tıkla açıklama:** Seçilen bulguyu yapay zekâ danışmanı kanıtıyla birlikte açıklar

```mermaid
flowchart LR
    A["Klasör, ZIP veya GitHub"] --> B["Güvenlik denetimi"]
    B --> C["PolyMetric<br/>sözdizimi ağacı ve ölçüm"]
    C --> D["Kural motoru<br/>bulgu ve kalite skoru"]
    D --> E["Bulgular, grafik, rapor"]
    E --> F["AI danışmanı<br/>bulguyu açıklar"]
```

## Diğer modüller

<table>
  <tr>
    <td width="50%"><img src="docs/readme/danisman.png" alt="Teknik danışman ekranı"><br><b>Teknik Danışman</b><br>Gemini veya OpenAI ile çalışır; internet ya da anahtar yoksa çevrimdışı açıklamaya geçer.</td>
    <td width="50%"><img src="docs/readme/fikir.png" alt="Idea-to-Architecture ekranı"><br><b>Idea-to-Architecture</b><br>Proje fikrinden gereksinim, açık soru, mimari seçenek ve UML taslağı üretir.</td>
  </tr>
  <tr>
    <td width="50%"><img src="docs/readme/benchmark_teorik.png" alt="Benchmark ekranı"><br><b>Benchmark</b><br>Ölçülen işlem sayısını teorik büyümeyle aynı grafikte karşılaştırır.</td>
    <td width="50%"><img src="docs/readme/ana_panel.png" alt="Ana panel"><br><b>Ana panel ve raporlama</b><br>Çalışmaları saklar, yeniden açar; PDF, CSV ve HTML olarak dışa aktarır.</td>
  </tr>
</table>

## Kurulum
Gerekenler: Windows, .NET 9 SDK, DevExpress WinForms 26.1 (lisans veya deneme sürümü) ve Python (3.15 ile denendi).

```powershell
powershell -ExecutionPolicy Bypass -File services/PolyMetric/setup.ps1   # bir kez, internet gerekir
dotnet run --project src/AlgoVision.UI
```

PolyMetric'i AlgoVision kendisi başlatır ve kapatır. Kurulu değilse yerel, daha yaklaşık bir analiz kullanılır ve ekranda bu belirtilir.

İlk girişte otomatik oluşturulan demo hesabı: `admin` / `Admin123!`

<details>
<summary><b>Kurulum dosyası (setup) üretme</b></summary>

`installer/Output/AlgoVision_Setup.exe` dosyasını üretir (Inno Setup 6 gerekir). .NET ve Python pakete dahildir; API anahtarı ve veritabanı dahil edilmez.

```powershell
powershell -ExecutionPolicy Bypass -File installer/build.ps1
```

</details>

<details>
<summary><b>Testleri çalıştırma</b></summary>

```powershell
dotnet test AlgoVision.sln
cd services/PolyMetric/backend; ../.venv/Scripts/python -m pytest
```

</details>

<details>
<summary><b>Proje yapısı</b></summary>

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
    ├── readme/            # bu sayfadaki görseller
    └── ProjectReport/
```

</details>

## Güvenlik ve Yapılandırma
- AI anahtarları kaynak koduna yazılmaz; `ALGOVISION_AI_KEY`, `GEMINI_API_KEY`, `OPENAI_API_KEY` ortam değişkenlerinden veya `.gitignore` altındaki `appsettings.Local.json` dosyasından okunur.
- PolyMetric'i kendiniz çalıştırıyorsanız adresini `ALGOVISION_POLYMETRIC_URL` ortam değişkeniyle verin.
- AI'a kaynak kod gönderilmez; yalnızca sorunuz, sohbet geçmişi ve bulgunun ölçümleri ile konumu gider.

## Emek
PolyMetric 5 kişilik bir ekip projesidir; ayrıntı için [services/PolyMetric/README.md](services/PolyMetric/README.md).
