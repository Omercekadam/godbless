// Albüm kapağından söz kartı ışığı için iki baskın renk. Kapak yalnızca bellekte, 32×32'ye küçültülerek okunur.

export type Rgb = [number, number, number]

const BUCKETS = 12 // 30° ton kovaları
const MIN_SHARE = 0.03 // bir kovanın renk sayılması için piksellerin en az %3'ü

function toHsl(r: number, g: number, b: number): [number, number, number] {
  const R = r / 255
  const G = g / 255
  const B = b / 255
  const max = Math.max(R, G, B)
  const min = Math.min(R, G, B)
  const l = (max + min) / 2
  if (max === min) return [0, 0, l]
  const d = max - min
  const s = l > 0.5 ? d / (2 - max - min) : d / (max + min)
  const h = max === R ? (G - B) / d + (G < B ? 6 : 0) : max === G ? (B - R) / d + 2 : (R - G) / d + 4
  return [h * 60, s, l]
}

function toRgb(h: number, s: number, l: number): Rgb {
  const c = (1 - Math.abs(2 * l - 1)) * s
  const x = c * (1 - Math.abs(((h / 60) % 2) - 1))
  const m = l - c / 2
  const [r, g, b] = h < 60 ? [c, x, 0] : h < 120 ? [x, c, 0] : h < 180 ? [0, c, x] : h < 240 ? [0, x, c] : h < 300 ? [x, 0, c] : [c, 0, x]
  return [Math.round((r + m) * 255), Math.round((g + m) * 255), Math.round((b + m) * 255)]
}

// Işık koyu zeminde görünsün diye: doygunluk en az 0,45, açıklık 0,45–0,85.
function vivid(r: number, g: number, b: number): Rgb {
  const [h, s, l] = toHsl(r, g, b)
  return toRgb(h, Math.max(s, 0.45), Math.min(Math.max(l, 0.45), 0.85))
}

/** RGBA pikseller (32×32) → en kalabalık iki ton; aralarında en az 2 kova (60°) olmalı. Bulunamayan → fallback. */
export function dominantPair(pixels: Uint8ClampedArray, fallback: [Rgb, Rgb]): [Rgb, Rgb] {
  const count = new Array<number>(BUCKETS).fill(0)
  const sum = Array.from({ length: BUCKETS }, () => [0, 0, 0])
  let total = 0
  for (let i = 0; i + 3 < pixels.length; i += 4) {
    if (pixels[i + 3] < 128) continue
    total++
    const r = pixels[i], g = pixels[i + 1], b = pixels[i + 2]
    const [h, s, l] = toHsl(r, g, b)
    if (s < 0.25 || l < 0.12 || l > 0.92) continue
    const k = Math.floor(h / (360 / BUCKETS)) % BUCKETS
    count[k]++
    sum[k][0] += r
    sum[k][1] += g
    sum[k][2] += b
  }
  const enough = (k: number) => total > 0 && count[k] / total >= MIN_SHARE
  const color = (k: number) => vivid(sum[k][0] / count[k], sum[k][1] / count[k], sum[k][2] / count[k])

  let first = -1
  for (let k = 0; k < BUCKETS; k++) if (enough(k) && (first < 0 || count[k] > count[first])) first = k
  if (first < 0) return fallback
  let second = -1
  for (let k = 0; k < BUCKETS; k++) {
    const gap = Math.min(Math.abs(k - first), BUCKETS - Math.abs(k - first))
    if (gap >= 2 && enough(k) && (second < 0 || count[k] > count[second])) second = k
  }
  return [color(first), second < 0 ? fallback[1] : color(second)]
}

/** Kapak veri adresinden iki renk; kapak yoksa ya da okunamazsa fallback. */
export async function coverColors(dataUrl: string | undefined, fallback: [Rgb, Rgb]): Promise<[Rgb, Rgb]> {
  if (!dataUrl) return fallback
  try {
    const img = new Image()
    img.src = dataUrl
    await img.decode()
    const canvas = document.createElement('canvas')
    canvas.width = canvas.height = 32
    const ctx = canvas.getContext('2d', { willReadFrequently: true })
    if (!ctx) return fallback
    ctx.drawImage(img, 0, 0, 32, 32)
    return dominantPair(ctx.getImageData(0, 0, 32, 32).data, fallback)
  } catch {
    return fallback
  }
}
