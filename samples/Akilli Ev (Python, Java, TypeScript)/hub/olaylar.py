"""Olay dağıtımı. kurallar.py ile karşılıklı bağımlıdır (bilerek)."""
from . import kurallar

_dinleyiciler = []


def dinle(fonksiyon):
    _dinleyiciler.append(fonksiyon)


def yayinla(ad):
    for fonksiyon in _dinleyiciler:
        fonksiyon(ad)


def olcum_geldi(olcum):
    return kurallar.karar_ver(olcum["sicaklik"], olcum["nem"], olcum["hareket"], olcum["saat"], True, "normal")
