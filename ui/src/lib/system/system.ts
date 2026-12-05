// Sistem ve ag verisinin bicimlenmesi ve esikleri (spec 7). Esikler ayarlanabilir; CPU esigi belirli sure surmeli.

export type SystemThresholds = { cpuPct: number; cpuHoldSec: number; ramPct: number; gpuTempC: number }

export const DEFAULT_SYSTEM_THRESHOLDS: SystemThresholds = { cpuPct: 90, cpuHoldSec: 10, ramPct: 90, gpuTempC: 83 }

export type Level = 'ok' | 'warn'

// Deger esigin ustunde holdMs boyunca kalinca true (CPU %90, 10 sn).
export function sustained(limit: number, holdMs: number) {
  let since: number | null = null
  return (value: number | null, now: number): boolean => {
    if (value === null || value < limit) {
      since = null
      return false
    }
    since ??= now
    return now - since >= holdMs
  }
}

export const ramPct = (used: number, total: number) => (total > 0 ? Math.round((100 * used) / total) : 0)

export function formatBps(bps: number | null): string {
  if (bps === null) return '–'
  const bits = bps * 8
  if (bits >= 1e9) return `${(bits / 1e9).toFixed(1)} Gb/sn`
  if (bits >= 1e6) return `${(bits / 1e6).toFixed(1)} Mb/sn`
  if (bits >= 1e3) return `${Math.round(bits / 1e3)} kb/sn`
  return `${Math.round(bits)} b/sn`
}

export function formatUptime(sec: number): string {
  const d = Math.floor(sec / 86_400)
  const h = Math.floor((sec % 86_400) / 3600)
  const m = Math.floor((sec % 3600) / 60)
  if (d > 0) return `${d} g ${h} sa`
  if (h > 0) return `${h} sa ${m} dk`
  return `${m} dk`
}

export const formatMs = (ms: number | null) => (ms === null ? '–' : `${Math.round(ms)} ms`)

// Ag durumu: iki ping'den sorunun yerini cikarir (spec 7: modemde mi disarida mi).
export type NetState = 'ok' | 'no-internet' | 'no-gateway' | 'unknown'

export function netState(gatewayMs: number | null, internetMs: number | null, seen: boolean): NetState {
  if (!seen) return 'unknown'
  if (internetMs !== null) return 'ok'
  return gatewayMs === null ? 'no-gateway' : 'no-internet'
}

// Son 5 dk'lik kucuk grafik icin halka tampon (yalnizca normal modda doldurulur).
export function pushHistory(history: number[], value: number, max = 150): number[] {
  const next = history.length >= max ? history.slice(history.length - max + 1) : history.slice()
  next.push(value)
  return next
}

export function sparkPath(values: number[], width: number, height: number, maxValue = 100): string {
  if (values.length < 2) return ''
  const step = width / (values.length - 1)
  return values
    .map((v, i) => {
      const y = height - (Math.min(Math.max(v, 0), maxValue) / maxValue) * height
      return `${i === 0 ? 'M' : 'L'}${(i * step).toFixed(1)},${y.toFixed(1)}`
    })
    .join(' ')
}
