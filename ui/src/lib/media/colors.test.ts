import { describe, expect, test } from 'vitest'
import { dominantPair, type Rgb } from './colors'

const fallback: [Rgb, Rgb] = [
  [10, 132, 255],
  [191, 90, 242],
]

function image(fill: (x: number, y: number) => Rgb): Uint8ClampedArray {
  const px = new Uint8ClampedArray(32 * 32 * 4)
  for (let y = 0; y < 32; y++)
    for (let x = 0; x < 32; x++) {
      const [r, g, b] = fill(x, y)
      px.set([r, g, b, 255], (y * 32 + x) * 4)
    }
  return px
}

function hsl([r, g, b]: Rgb): [number, number, number] {
  const R = r / 255, G = g / 255, B = b / 255
  const max = Math.max(R, G, B), min = Math.min(R, G, B), l = (max + min) / 2
  if (max === min) return [0, 0, l]
  const d = max - min
  const s = l > 0.5 ? d / (2 - max - min) : d / (max + min)
  const h = max === R ? ((G - B) / d + (G < B ? 6 : 0)) * 60 : max === G ? ((B - R) / d + 2) * 60 : ((R - G) / d + 4) * 60
  return [h, s, l]
}

const hueGap = (a: number, b: number) => Math.min(Math.abs(a - b), 360 - Math.abs(a - b))

describe('dominantPair', () => {
  test('half red half blue gives one red-ish and one blue-ish color', () => {
    const [a, b] = dominantPair(image((x) => (x < 16 ? [220, 30, 40] : [30, 60, 220])), fallback)
    const hues = [hsl(a)[0], hsl(b)[0]]
    expect(hueGap(hues[0], hues[1])).toBeGreaterThan(60)
    expect(hues.some((h) => hueGap(h, 0) < 20)).toBe(true)
    expect(hues.some((h) => hueGap(h, 230) < 25)).toBe(true)
  })

  test('gray or black cover falls back', () => {
    expect(dominantPair(image(() => [128, 128, 128]), fallback)).toEqual(fallback)
    expect(dominantPair(image(() => [0, 0, 0]), fallback)).toEqual(fallback)
  })

  test('single hue keeps the fallback second color', () => {
    const [a, b] = dominantPair(image((x, y) => [200 + ((x + y) % 20), 40, 60]), fallback)
    expect(hueGap(hsl(a)[0], 350)).toBeLessThan(20)
    expect(b).toEqual(fallback[1])
  })

  test('result is clamped to saturation >= 0.45 and lightness 0.45-0.85', () => {
    const [a, b] = dominantPair(image((x) => (x < 16 ? [70, 30, 30] : [180, 230, 200])), fallback)
    for (const c of [a, b]) {
      const [, s, l] = hsl(c)
      expect(s).toBeGreaterThanOrEqual(0.44)
      expect(l).toBeGreaterThanOrEqual(0.44)
      expect(l).toBeLessThanOrEqual(0.86)
    }
  })
})
