// Spektrum cubuklari: cekirdekten saniyede ~30 kare gelir; burada tepeler yuvarlanir ve kareler arasi akitilir.

export const BARS = 40

// Komsulara yayma (1-2-3-2-1): tek tuk sivri cubuklar yerine yumusak tepeler. Kenarlarda agirlik yeniden olceklenir.
const KERNEL = [1, 2, 3, 2, 1]
export function smooth(bars: readonly number[]): number[] {
  return bars.map((_, i) => {
    let sum = 0
    let weight = 0
    for (let k = -2; k <= 2; k++) {
      const v = bars[i + k]
      if (v === undefined) continue
      sum += v * KERNEL[k + 2]
      weight += KERNEL[k + 2]
    }
    return sum / weight
  })
}

// Hizli yukselir, yavas iner; kare hizindan bagimsiz. Yerinde degistirir, hareket kaldiysa true doner.
export function ease(current: number[], target: readonly number[], dtMs: number): boolean {
  const up = 1 - Math.exp(-dtMs / 45)
  const down = 1 - Math.exp(-dtMs / 160)
  let moving = false
  for (let i = 0; i < current.length; i++) {
    const d = (target[i] ?? 0) - current[i]
    if (Math.abs(d) < 0.3) current[i] = target[i] ?? 0
    else {
      current[i] += d * (d > 0 ? up : down)
      moving = true
    }
  }
  return moving
}
