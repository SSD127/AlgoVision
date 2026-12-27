"""Ev otomasyonu kuralları. Bilerek iç içe ve karmaşık yazıldı."""
from . import olaylar


def karar_ver(sicaklik, nem, hareket, saat, evde, mod):
    if mod == "tatil":
        if hareket and not evde:
            olaylar.yayinla("alarm")
            return "alarm"
        return "bekle"
    if evde:
        if sicaklik < 18:
            if saat >= 6 and saat < 23:
                return "isit"
            elif nem > 70:
                return "nem_al"
        elif sicaklik > 26 and nem > 60:
            return "sogut"
        elif sicaklik > 28 or (sicaklik > 25 and hareket):
            return "havalandir"
        for esik in (30, 35, 40):
            if sicaklik > esik:
                olaylar.yayinla(f"sicak:{esik}")
    elif hareket:
        return "alarm" if saat < 6 or saat > 22 else "bildir"
    return "bekle"
