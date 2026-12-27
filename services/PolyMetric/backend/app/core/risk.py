"""
risk.py — Fonksiyon Risk Seviyesi Hesaplama

Seviye, McCabe'in V(G) degerine gore belirlenir (Thomas J. McCabe, "A Complexity
Measure", IEEE TSE, 1976; sik kullanilan bantlar):
  - low      : 1-10
  - moderate : 11-20
  - high     : 21-50
  - critical : 50 uzeri

Halstead hacmi (V = N * log2(n)) 1000'i asan fonksiyonlar cok fazla bilgi tasir;
V(G) en az 6 ise seviye bir basamak yukselir. Boylece dallanmasi olmayan uzun ama
duz kod tek basina riskli sayilmaz, Halstead de McCabe'yi golgede birakmaz.

Onceki surum Halstead Effort'u puana ekliyordu; Effort siradan fonksiyonlarda bile
ust siniri doldurdugu icin fonksiyonlarin cogu "critical" cikiyordu.
"""

from typing import Literal

RiskLevel = Literal["low", "moderate", "high", "critical"]

# Halstead hacminin yuksek sayildigi sinir ve seviyeyi etkileyebilmesi icin gereken en dusuk V(G)
HALSTEAD_VOLUME_LIMIT = 1000.0
MIN_COMPLEXITY_FOR_VOLUME = 6

_LEVELS: tuple[RiskLevel, ...] = ("low", "moderate", "high", "critical")


def calculate_risk_level(cyclomatic_complexity: int, halstead_volume: float = 0.0) -> RiskLevel:
    """McCabe bandini, gerekirse Halstead hacmine gore bir basamak yukseltip dondurur."""
    band = sum(cyclomatic_complexity > limit for limit in (10, 20, 50))
    if halstead_volume > HALSTEAD_VOLUME_LIMIT and cyclomatic_complexity >= MIN_COMPLEXITY_FOR_VOLUME:
        band = min(band + 1, len(_LEVELS) - 1)
    return _LEVELS[band]


def risk_label_tr(level: RiskLevel) -> str:
    # Risk seviyesini Türkçe etiket olarak döndürür; frontend gösterimi için
    return {
        "low": "Dusuk Risk",
        "moderate": "Orta Risk",
        "high": "Yuksek Risk",
        "critical": "Kritik Risk",
    }[level]
