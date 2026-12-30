using System.Globalization;
using System.Text.RegularExpressions;

namespace AlgoVision.Engine.ArchitectureDesign;

/// <summary>
/// Finds the domain concepts named in a Turkish project idea and writes the UML drafts with them.
/// It is a dictionary, not a language model: an idea without a known concept gets one entity named after its title.
/// </summary>
public sealed class IdeaDomainModel
{
    private enum Role { Record, Item, Actor, Place }

    private sealed record Concept(string Name, string Label, Role Role, string Stems, params string[] Members);

    // Record: what the system creates (picked as the main entity first). Stems are the beginnings of Turkish words.
    private static readonly Concept[] Concepts =
    [
        new("Appointment", "Randevu", Role.Record, "randevu", "+DateTime StartsAt", "+string Status"),
        new("Reservation", "Rezervasyon", Role.Record, "rezervasyon", "+DateTime StartsAt", "+string Status"),
        new("Order", "Sipariş", Role.Record, "sipariş", "+decimal Total", "+string Status"),
        new("Shipment", "Gönderi", Role.Record, "kargo gönderi", "+string TrackingNumber", "+string Status"),
        new("Ticket", "Bilet", Role.Record, "bilet", "+string SeatNumber", "+decimal Price"),
        new("Loan", "Ödünç", Role.Record, "ödünç", "+DateTime BorrowedAt", "+DateTime DueAt"),
        new("Exam", "Sınav", Role.Record, "sınav", "+DateTime StartsAt", "+int DurationMinutes"),
        new("Assignment", "Ödev", Role.Record, "ödev", "+string Title", "+DateTime DueAt"),
        new("Prescription", "Reçete", Role.Record, "reçete", "+DateTime IssuedAt", "+string Dosage"),
        new("Expense", "Harcama", Role.Record, "harcama gider masraf", "+decimal Amount", "+DateTime SpentAt"),
        new("TaskItem", "Görev", Role.Record, "görev", "+string Title", "+DateTime DueAt"),
        new("Listing", "İlan", Role.Record, "ilan", "+string Title", "+decimal Price"),
        new("Workout", "Antrenman", Role.Record, "antrenman egzersiz", "+DateTime Date", "+int DurationMinutes"),
        new("Measurement", "Ölçüm", Role.Record, "ölçüm", "+double Value", "+DateTime MeasuredAt"),
        new("Invoice", "Fatura", Role.Item, "fatura", "+string Number", "+decimal Total"),
        new("Payment", "Ödeme", Role.Item, "ödeme", "+decimal Amount", "+string Status"),
        new("Product", "Ürün", Role.Item, "ürün", "+string Name", "+decimal Price"),
        new("Stock", "Stok", Role.Item, "stok stoğ", "+int Quantity", "+int MinimumLevel"),
        new("Category", "Kategori", Role.Item, "kategori", "+string Name"),
        new("Cart", "Sepet", Role.Item, "sepet", "+decimal Total"),
        new("Book", "Kitap", Role.Item, "kitap kitab", "+string Title", "+string Author"),
        new("Desk", "Masa", Role.Item, "masa", "+string Number", "+bool IsAvailable"),
        new("Room", "Oda", Role.Item, "oda", "+string Number", "+int Capacity"),
        new("Course", "Ders", Role.Item, "ders kurs", "+string Name", "+int Credit"),
        new("Question", "Soru", Role.Item, "soru", "+string Text", "+string Answer"),
        new("Grade", "Not", Role.Item, "not", "+double Score"),
        new("Route", "Rota", Role.Item, "rota güzergah", "+double Distance", "+int StopCount"),
        new("Vehicle", "Araç", Role.Item, "araç arac araba", "+string Plate", "+string Model"),
        new("Medicine", "İlaç", Role.Item, "ilaç ilac", "+string Name", "+int Quantity"),
        new("Movie", "Film", Role.Item, "film", "+string Title", "+int DurationMinutes"),
        new("Song", "Şarkı", Role.Item, "şarkı müzik müziğ", "+string Title", "+string Artist"),
        new("Event", "Etkinlik", Role.Item, "etkinlik etkinliğ", "+string Name", "+DateTime StartsAt"),
        new("Flight", "Uçuş", Role.Item, "uçuş", "+string Number", "+DateTime DepartsAt"),
        new("MenuItem", "Yemek", Role.Item, "yemek yemeğ menü", "+string Name", "+decimal Price"),
        new("Recipe", "Tarif", Role.Item, "tarif", "+string Name", "+int Minutes"),
        new("Comment", "Yorum", Role.Item, "yorum", "+string Text", "+int Rating"),
        new("Message", "Mesaj", Role.Item, "mesaj sohbet", "+string Text", "+DateTime SentAt"),
        new("Photo", "Fotoğraf", Role.Item, "fotoğraf", "+string FilePath", "+DateTime TakenAt"),
        new("Game", "Oyun", Role.Item, "oyun", "+string Name", "+int Score"),
        new("Budget", "Bütçe", Role.Item, "bütçe", "+decimal Limit", "+string Period"),
        new("Device", "Cihaz", Role.Item, "cihaz", "+string Name", "+bool IsOnline"),
        new("Sensor", "Sensör", Role.Item, "sensör", "+string Type", "+double LastValue"),
        new("Pet", "Evcil Hayvan", Role.Item, "evcil hayvan", "+string Name", "+string Species"),
        new("Property", "Emlak", Role.Item, "emlak daire konut", "+string Address", "+decimal Price"),
        new("Student", "Öğrenci", Role.Actor, "öğrenci", "+string Number", "+string FullName"),
        new("Teacher", "Öğretmen", Role.Actor, "öğretmen", "+string FullName", "+string Branch"),
        new("Patient", "Hasta", Role.Actor, "hasta", "+string FullName", "+DateTime BirthDate"),
        new("Doctor", "Doktor", Role.Actor, "doktor hekim", "+string FullName", "+string Specialty"),
        new("Customer", "Müşteri", Role.Actor, "müşteri", "+string FullName", "+string Phone"),
        new("Player", "Oyuncu", Role.Actor, "oyuncu", "+string Nickname", "+int Level"),
        new("Passenger", "Yolcu", Role.Actor, "yolcu", "+string FullName", "+string Phone"),
        new("Driver", "Sürücü", Role.Actor, "sürücü şoför kurye", "+string FullName", "+string Phone"),
        new("Employee", "Personel", Role.Actor, "personel", "+string FullName", "+string Title"),
        new("Member", "Üye", Role.Actor, "üye", "+string FullName", "+DateTime JoinedAt"),
        new("Company", "Firma", Role.Place, "firma şirket", "+string Name", "+string ApiAddress"),
        new("Supplier", "Tedarikçi", Role.Place, "tedarikçi", "+string Name", "+string Phone"),
        new("Warehouse", "Depo", Role.Place, "depo", "+string Name", "+string Address"),
        new("Library", "Kütüphane", Role.Place, "kütüphane", "+string Name", "+string Address"),
        new("Hospital", "Hastane", Role.Place, "hastane", "+string Name", "+string Address"),
        new("Hotel", "Otel", Role.Place, "otel", "+string Name", "+string Address"),
        new("Restaurant", "Restoran", Role.Place, "restoran lokanta", "+string Name", "+string Address"),
        new("School", "Okul", Role.Place, "okul", "+string Name", "+string Address")
    ];

    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    private static readonly HashSet<string> TitleFillers =
    [
        "bir", "yeni", "akıllı", "online", "çevrimiçi", "dijital", "mobil", "web", "genel", "basit", "sistem", "sistemi", "proje", "projesi",
        "uygulama", "uygulaması", "platform", "platformu", "yönetim", "yönetimi", "takip", "takibi", "otomasyon", "otomasyonu", "programı", "tasarımı", "ve", "ile", "için"
    ];

    private readonly Concept _main;
    private readonly List<Concept> _others;
    private readonly string _actor;
    private readonly string _provider;
    private readonly string[] _providerTypes;
    private readonly bool _cancels, _tracks, _reports, _routes, _notifies, _books;

    public IdeaDomainModel(string title, string description)
    {
        var words = Regex.Matches($"{title} {description}".ToLower(Turkish), @"\p{L}+").Select(m => m.Value).ToList();
        var found = words.Select(Find).OfType<Concept>().Distinct().ToList();

        _main = found.FirstOrDefault(c => c.Role == Role.Record)
                ?? found.FirstOrDefault(c => c.Role == Role.Item)
                ?? found.FirstOrDefault()
                ?? FromTitle(title);
        // A place is usually only the setting of the idea, so it comes after the things it holds.
        _others = found.Where(c => c != _main).OrderBy(c => c.Role == Role.Place ? 1 : 0).ToList();
        if (found.Any(c => c.Name == "Restaurant"))
            _others = _others.Select(c => c.Name == "Desk" ? c with { Name = "DiningTable" } : c).ToList();
        _actor = found.FirstOrDefault(c => c.Role == Role.Actor)?.Name ?? "User";

        bool Mentions(params string[] stems) => words.Any(w => stems.Any(w.StartsWith));
        _cancels = Mentions("iptal");
        _tracks = Mentions("takip", "takib", "izle", "durum");
        _reports = Mentions("rapor", "istatistik", "istatistiğ");
        _routes = Mentions("rota", "güzergah");
        _notifies = Mentions("bildirim", "hatırlat", "uyarı");
        _books = _main.Name is "Appointment" or "Reservation" or "Ticket" or "Loan";

        var pays = found.Any(c => c.Name == "Payment") && _main.Name != "Shipment";
        _provider = pays ? "IPaymentProvider" : $"I{_main.Name}Provider";
        _providerTypes = pays ? ["CardPaymentProvider", "TransferPaymentProvider"] : [$"{_main.Name}ProviderA", $"{_main.Name}ProviderB"];
    }

    /// <summary>Route segment such as "shipments".</summary>
    public string Resource => Plural(_main.Name).ToLowerInvariant();

    public string Label => _main.Label;

    public string Tables => string.Join(", ", _others.Prepend(_main).Take(5).Select(c => Plural(c.Name)).Append("Users").Distinct());

    public string ClassDiagram(bool withProvider)
    {
        var service = $"{_main.Name}Service";
        var lines = new List<string> { "classDiagram" };
        void Type(string name, string? stereotype, params string[] members)
        {
            lines.Add($"    class {name} {{");
            if (stereotype != null) lines.Add($"        <<{stereotype}>>");
            lines.AddRange(members.Select(m => $"        {m}"));
            lines.Add("    }");
        }

        var methods = new List<string> { $"+CreateAsync(request)" };
        if (_cancels) methods.Add("+CancelAsync(id)");
        if (_tracks) methods.Add("+GetStatusAsync(id)");
        if (_routes) methods.Add("+FindRouteAsync(from, to)");
        if (_reports) methods.Add("+BuildReportAsync(period)");
        if (methods.Count == 1) methods.Add("+ListAsync(filter)");

        var repository = $"I{_main.Name}Repository";
        var related = _others.Take(withProvider ? 2 : 3).ToList();
        Type(service, null, methods.Take(4).ToArray());
        Type(repository, "interface", _books ? "+IsAvailableAsync(time)" : "+GetByIdAsync(id)", "+SaveAsync(entity)");
        Type(_main.Name, null, _main.Members);
        foreach (var concept in related) Type(concept.Name, null, concept.Members);
        if (withProvider)
        {
            Type(_provider, "interface", "+string Name", "+SendAsync(request)");
            foreach (var type in _providerTypes) Type(type, null, "+SendAsync(request)");
        }

        lines.Add($"    {service} --> {repository}");
        lines.Add($"    {repository} ..> {_main.Name}");
        lines.AddRange(related.Select(c => $"    {_main.Name} --> {c.Name}"));
        if (withProvider)
        {
            lines.Add($"    {service} --> {_provider}");
            lines.AddRange(_providerTypes.Select(t => $"    {_provider} <|.. {t}"));
        }
        return string.Join("\n", lines);
    }

    public string SequenceDiagram(bool withProvider)
    {
        string screen = $"{_main.Name}Screen", service = $"{_main.Name}Service", repository = $"{_main.Name}Repository";
        var provider = _provider[1..];
        var name = _main.Label.ToLower(Turkish);
        var lines = new List<string> { "sequenceDiagram" };
        foreach (var participant in new[] { _actor, screen, service }.Concat(withProvider ? [provider] : []).Append(repository))
            lines.Add($"    participant {participant}");

        lines.Add($"    {_actor}->>{screen}: Yeni {name} bilgileri");
        lines.Add($"    {screen}->>{service}: Doğrulanmış istek");
        if (withProvider)
        {
            lines.Add($"    {service}->>{provider}: Seçilen sağlayıcıya ilet");
            lines.Add($"    {provider}-->>{service}: Sağlayıcı yanıtı");
        }
        else if (_books)
        {
            lines.Add($"    {service}->>{repository}: Aynı zamanda kayıt var mı?");
            lines.Add($"    {repository}-->>{service}: Uygun");
        }
        lines.Add($"    {service}->>{repository}: Kaydet ({name})");
        lines.Add($"    {repository}-->>{service}: Kayıt numarası");
        lines.Add($"    {service}-->>{screen}: Sonuç");
        lines.Add($"    {screen}-->>{_actor}: {(_notifies ? "Onay ve bildirim" : "Onay")}");
        return string.Join("\n", lines);
    }

    /// <summary>One box per module.</summary>
    public string ModuleDiagram(bool withProvider)
    {
        var modules = _others.Where(c => c.Role != Role.Place).Take(2).Prepend(_main).Select(c => $"{c.Label} Modülü").ToList();
        if (_reports) modules.Add("Raporlama Modülü");
        var lines = new List<string> { "flowchart LR", "    UI[\"Kullanıcı Arayüzü\"] --> App[\"Uygulama Katmanı\"]" };
        for (int i = 0; i < modules.Count; i++)
        {
            lines.Add($"    App --> M{i + 1}[\"{modules[i]}\"]");
            lines.Add($"    M{i + 1} --> DB[(\"Veritabanı\")]");
        }
        if (withProvider) lines.Add("    App --> Ext[\"Sağlayıcı Bağlantıları\"]");
        return string.Join("\n", lines);
    }

    public string LayerDiagram() => string.Join("\n",
        "flowchart LR",
        $"    UI[\"{_main.Label} Ekranları\"] --> Biz[\"İş Katmanı ({_main.Name}Service)\"]",
        $"    Biz --> Data[\"Veri Erişimi ({_main.Name}Repository)\"]",
        "    Data --> DB[(\"Veritabanı\")]");

    public string ServiceDiagram()
    {
        var lines = new List<string>
        {
            "flowchart LR",
            $"    UI[\"{_main.Label} İstemcisi\"] --> API[\"Çekirdek API\"]",
            $"    API --> Main[\"{_main.Label} Servisi\"]",
            "    API --> Ext[\"Entegrasyon Servisi (HTTP/JSON)\"]",
            "    Main --> DB[(\"Veritabanı\")]",
            "    Ext --> Queue[(\"Yeniden Deneme Kuyruğu\")]"
        };
        if (_reports) lines.Insert(4, "    API --> Report[\"Raporlama Servisi\"]");
        return string.Join("\n", lines);
    }

    private static Concept? Find(string word) => Concepts
        .SelectMany(c => c.Stems.Split(' ').Select(stem => (Concept: c, Stem: stem)))
        .Where(x => Matches(word, x.Stem))
        .OrderByDescending(x => x.Stem.Length)
        .Select(x => x.Concept)
        .FirstOrDefault();

    /// <summary>A short stem starts many unrelated words (oda/odak, not/noter), so only a plural or case ending may follow it.</summary>
    private static bool Matches(string word, string stem)
    {
        if (!word.StartsWith(stem, StringComparison.Ordinal) || word is "masaüstü" or "hastalık") return false;
        return stem.Length > 5 || Regex.IsMatch(word[stem.Length..], @"^(l[ae]r\p{L}*|[yns]?[ıiuüae](n[ıiuüae]?n?|n?d[ae]n?|yl[ae]|m|s[ıiuü]n?[ıiuüae]?)?|[dt][ae]n?|l[ae]|n[ıiuü]n)?$");
    }

    private static Concept FromTitle(string title)
    {
        var word = Regex.Matches(title.ToLower(Turkish), @"\p{L}+").Select(m => m.Value).FirstOrDefault(w => w.Length > 2 && !TitleFillers.Contains(w));
        if (word == null) return new Concept("Record", "Kayıt", Role.Record, string.Empty, "+string Name", "+DateTime CreatedAt");
        var ascii = string.Concat(word.Select(c => "çğıöşü".IndexOf(c) is >= 0 and var i ? "cgiosu"[i] : c));
        return new Concept(char.ToUpperInvariant(ascii[0]) + ascii[1..], char.ToUpper(word[0], Turkish) + word[1..], Role.Record, string.Empty, "+string Name", "+DateTime CreatedAt");
    }

    private static string Plural(string name) =>
        name.EndsWith('y') && !"aeiou".Contains(name[^2]) ? name[..^1] + "ies" : name.EndsWith('s') ? name + "es" : name + "s";
}
