import { Olcum, olcumGetir } from "./api";

export function renk(o: Olcum): string {
  if (o.sicaklik > 28 || o.nem > 75) return "red";
  return o.sicaklik < 16 ? "blue" : "green";
}

export function Panel({ olcum }: { olcum: Olcum }) {
  return <div style={{ color: renk(olcum) }} onClick={() => olcumGetir("/hub")}>{olcum.sicaklik}°</div>;
}
