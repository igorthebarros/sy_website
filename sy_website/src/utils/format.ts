/** Long pt-BR date ("21 de dezembro de 2026") in the photographer's time zone. */
export function formatAlbumDate(isoUtc: string, timeZone = "America/Sao_Paulo"): string {
  return new Intl.DateTimeFormat("pt-BR", {
    day: "numeric",
    month: "long",
    year: "numeric",
    timeZone,
  }).format(new Date(isoUtc));
}

export function formatPhotoCount(n: number): string {
  return n === 1 ? "1 foto" : `${n} fotos`;
}
