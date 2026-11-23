// Bekleme suresinin kisa gosterimi: "şimdi", "12 dk", "2 sa".
export function formatWaiting(ms: number): string {
  if (ms < 60_000) return 'şimdi'
  const minutes = Math.floor(ms / 60_000)
  if (minutes < 60) return `${minutes} dk`
  return `${Math.floor(minutes / 60)} sa`
}
