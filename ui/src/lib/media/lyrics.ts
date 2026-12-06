import type { MediaState } from '../bridge/types'

// Sarki sozleri (LRCLIB, cekirdek arar): satir secimi ve bir sonraki satira kalan sure.

export type LyricLine = { t: number; text: string }
export type LyricsStatus = 'loading' | 'ok' | 'plain' | 'instrumental' | 'none' | 'error'
export type LyricsData = { title: string; artist: string; status: LyricsStatus; lines: LyricLine[] | null; plain: string | null }

export const lyricsKey = (title: string, artist: string) => `${title}\u0000${artist}`

// En son baslamis satir; ilk satirdan once -1. Satirlar zamana gore sirali gelir.
export function lineAt(lines: readonly LyricLine[], positionMs: number): number {
  let lo = 0
  let hi = lines.length - 1
  let found = -1
  while (lo <= hi) {
    const mid = (lo + hi) >> 1
    if (lines[mid].t <= positionMs) {
      found = mid
      lo = mid + 1
    } else hi = mid - 1
  }
  return found
}

// Bir sonraki satira kalan ms; satir kalmadiysa null. Zamanlayici her satirda bir kez kurulur (surekli yenileme yok).
export function untilNext(lines: readonly LyricLine[], positionMs: number): number | null {
  const next = lines[lineAt(lines, positionMs) + 1]
  return next ? Math.max(0, next.t - positionMs) : null
}

// Gosterilecek satir araligi [start, end): su anki satir ortada; basta ve sonda kaydirilir.
export function windowAround(total: number, index: number, count: number): [number, number] {
  if (total <= count) return [0, total]
  const center = Math.max(0, index)
  const start = Math.min(Math.max(0, center - Math.floor((count - 1) / 2)), total - count)
  return [start, start + count]
}

// Cekirdekle ayni secim: calan oturum, ikisi de caliyorsa Windows'un su anki oturumu.
export function pickSession(sessions: readonly MediaState[]): MediaState | undefined {
  const score = (s: MediaState) => (s.status === 'playing' ? 2 : 0) + (s.isCurrent ? 1 : 0)
  return [...sessions].sort((a, b) => score(b) - score(a))[0]
}

// Bellekte en fazla 10 parcanin sozu tutulur.
export function rememberLyrics(map: Record<string, LyricsData>, d: LyricsData, max = 10): Record<string, LyricsData> {
  const key = lyricsKey(d.title, d.artist)
  const rest = Object.entries(map).filter(([k]) => k !== key)
  return Object.fromEntries([...rest.slice(Math.max(0, rest.length - (max - 1))), [key, d]])
}
