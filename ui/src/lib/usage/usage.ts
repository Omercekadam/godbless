import type { UsageWindow } from '../bridge/types'
import type { Settings } from '../settings/settings'

// Kullanim karti: Claude ve Antigravity. S ve M'de secili olan, L'de istenirse ikisi birden gorunur;
// yalnizca gorunen kaynak sorulur (app.svelte.ts sendMonitors).
export type UsageSource = 'claude' | 'antigravity'

export function shownSources(s: Pick<Settings, 'usageSource' | 'usageBoth'>, installed: boolean, large: boolean): UsageSource[] {
  if (!installed) return ['claude']
  return large && s.usageBoth ? ['claude', 'antigravity'] : [s.usageSource]
}

const resetMs = (w: UsageWindow | null) => (w?.resetsAt ? w.resetsAt * 1000 : null)
export const pct = (w: UsageWindow | null, now: number) => (w === null || (resetMs(w) ?? Infinity) <= now ? 0 : Math.round(w.usedPercentage))

const hm = new Intl.DateTimeFormat('tr-TR', { hour: '2-digit', minute: '2-digit' })
const dayHm = new Intl.DateTimeFormat('tr-TR', { weekday: 'short', hour: '2-digit', minute: '2-digit' })
export function resetText(w: UsageWindow | null, week: boolean, now: number): string {
  const at = resetMs(w)
  if (at === null) return ''
  return at <= now ? 'sıfırlandı' : `${(week ? dayHm : hm).format(at)} sıfırlanır`
}

// Antigravity kendi ekraninda kalani gosterir; karsilastirilabilsin diye kart onu da yazar.
export const leftText = (w: UsageWindow | null, now: number) => `%${100 - pct(w, now)} kaldı`
