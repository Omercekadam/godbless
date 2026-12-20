// Fotografin kartta gorunen parcasi. x, y: 0 sol/ust, 1 sag/alt (CSS object-position gibi); zoom 1: karti tam
// dolduran en kucuk olcek. Kartin orani degisince (S/M/L, serit) ayni degerlerle yeniden hesaplanir.

export type Frame = { x: number; y: number; zoom: number }
export type Rect = { left: number; top: number; width: number; height: number }

export const CENTER: Frame = { x: 0.5, y: 0.5, zoom: 1 }
export const MAX_ZOOM = 3

const clamp = (v: number, lo: number, hi: number) => Math.min(hi, Math.max(lo, v))

// Gorunen dikdortgen, gorselin orani olarak (0-1). Oranlar: genislik / yukseklik.
export function visibleRect(image: number, box: number, f: Frame): Rect {
  const width = Math.min(1, box / image) / f.zoom
  const height = Math.min(1, image / box) / f.zoom
  return { left: f.x * (1 - width), top: f.y * (1 - height), width, height }
}

// Gorunen parcayi gorselin orani kadar (dx, dy) kaydirir; gorselin disina cikmaz.
export function moveBy(image: number, box: number, f: Frame, dx: number, dy: number): Frame {
  const r = visibleRect(image, box, f)
  const along = (start: number, size: number, d: number, old: number) => (size > 0.999 ? old : clamp((start + d) / (1 - size), 0, 1))
  return { ...f, x: along(r.left, r.width, dx, f.x), y: along(r.top, r.height, dy, f.y) }
}

export const zoomTo = (f: Frame, zoom: number): Frame => ({ ...f, zoom: clamp(zoom, 1, MAX_ZOOM) })

// visibleRect ile ayni sonucu veren CSS: object-fit cover + object-position + ayni noktadan buyutme.
export function frameStyle(f: Frame): string {
  const at = `${(f.x * 100).toFixed(2)}% ${(f.y * 100).toFixed(2)}%`
  return `object-position: ${at}; transform-origin: ${at}; transform: scale(${f.zoom.toFixed(3)})`
}

export function sanitizeFrames(value: unknown): Record<string, Frame> {
  const out: Record<string, Frame> = {}
  if (typeof value !== 'object' || value === null) return out
  for (const [id, f] of Object.entries(value as Record<string, Partial<Frame> | null>).slice(0, 200)) {
    if (!/^[0-9a-f]{24}$/.test(id) || !f || ![f.x, f.y, f.zoom].every((n) => Number.isFinite(n))) continue
    out[id] = { x: clamp(f.x!, 0, 1), y: clamp(f.y!, 0, 1), zoom: clamp(f.zoom!, 1, MAX_ZOOM) }
  }
  return out
}
