export interface Olcum { sicaklik: number; nem: number }

export async function olcumGetir(adres: string): Promise<Olcum> {
  const yanit = await fetch(`${adres}/olcum`);
  if (!yanit.ok) throw new Error("Hub yanıt vermedi");
  return yanit.json();
}
