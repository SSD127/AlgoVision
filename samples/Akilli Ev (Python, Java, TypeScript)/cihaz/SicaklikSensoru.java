package cihaz;

public class SicaklikSensoru implements Sensor {
    private double son = 20;

    @Override
    public double oku() {
        return son;
    }

    public String durum(int pil, boolean bagli) {
        if (!bagli || pil <= 0) return "kapali";
        switch (pil / 25) {
            case 0: return "kritik";
            case 1: return "dusuk";
            default: return "iyi";
        }
    }
}
