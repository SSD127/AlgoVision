# PolyMetric Servis Sözleşmesi

AlgoVision, `AlgoVision.Analysis.Contracts` üzerinden bu servise HTTP/JSON ile bağlanır.

## Kurulum ve başlatma
1. Bir kez (internet ve Python gerekir): `powershell -ExecutionPolicy Bypass -File services/PolyMetric/setup.ps1`
2. AlgoVision açılırken servisi boş bir yerel portta kendisi başlatır, kapanınca servis de kapanır.
3. Servisi kendiniz çalıştırıyorsanız adresini `ALGOVISION_POLYMETRIC_URL` ortam değişkeniyle verin.

Servis yoksa AlgoVision metin kalıplarına dayanan yerel analizi kullanır ve ekranda hangi motorun çalıştığını yazar.

## Uçlar
- `GET /health` → `status`, `engine`, `version`, `supported_languages`
- `POST /api/v1/analyze`
  - İstek: `source_type`, `source_location` (bilgi amaçlı) ve `files`: `[{ "path", "content" }]`. Klasör, ZIP ve GitHub kaynaklarını AlgoVision güvenlik denetiminden geçirip okur; servis diske veya ağa erişmez, kodu çalıştırmaz.
  - Yanıt: `status`, `engine_version`, `language_inventory`, `files` (dosya ve fonksiyon ölçümleri), `metrics`, `dependency_graph` (`nodes`, `edges`, `cycles`), `findings` (boş; bulguları AlgoVision'ın kural motoru üretir), `warnings`

## Ölçüm tanımları
- **McCabe:** 1 + `if`, döngü, `catch`, üçlü ifade, her `case` (default hariç), `&&`, `||`. İç fonksiyonlar ayrı sayılır.
- **Risk:** McCabe 1–10 düşük, 11–20 orta, 21–50 yüksek, 50 üstü kritik. Halstead hacmi 1000'i aşar ve McCabe en az 6 olursa bir basamak yükselir.
- **Bağımlılık:** import'lar proje içindeki dosyalara çözülür. C# ve Java'da `using`/`import` tek başına sayılmaz, görünür isim uzayındaki bir türün adının dosyada geçmesi gerekir (isim eşleşmesi; derleyici kadar kesin değildir).
- **Kalite skoru (AlgoVision):** 100 − 1000 satır başına düşen, önem ve tespit güveniyle ağırlıklı bulgu puanı.
