# Örnek projeler

Repository Intelligence ekranındaki **Örnekler** menüsünde görünürler; internet gerekmez. Kod, analizörün bulgu üretmesi için **bilerek kusurlu** yazıldı ve çalıştırılmak için değildir.

| Proje | Gösterdiği |
|---|---|
| Siparis Sistemi (C#) | Katman ihlali (Ui → DataAccess), Business içinde döngü, yüksek McCabe, SQL birleştirme |
| Akilli Ev (Python, Java, TypeScript) | Tek analizde üç dil, Python modülleri arasında döngü, iç içe koşullar |

## Sunum akışı
1. **Örnekler → Siparis Sistemi (C#)**: Bulgular sekmesinde katman ihlali, döngü ve SQL birleştirme; grafikte döngü kırmızı.
2. **Riskli Fonksiyonlar → `PriceCalculator.Calculate`** (McCabe 23) → **AI ile Açıkla**.
3. **Örnekler → Akilli Ev**: tek analizde üç dil.
4. **Örnekler → AlgoVision (kendi kaynak kodu)**: 10 modülün grafiği; bir kutuya tıklayınca yalnızca onun bağları kalır.
5. İnternet varsa **Public GitHub URL** ile bir depo; yoksa 1–4 internetsiz de çalışır (AI açıklaması çevrimdışı metne döner).
