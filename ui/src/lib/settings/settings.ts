import { DEFAULT_THRESHOLDS, type Thresholds } from '../notifications/board'
import type { SkeletonId } from '../theme/types'

export type Settings = {
  version: 1
  skeleton: SkeletonId
  keywords: string[]
  thresholds: Thresholds
  eveningHour: number
  gameExceptions: string[]
  hotkeys: { hidden: string; nextProfile: string; focusPanel: string }
  // Kayit defterine ancak ilk acilista kullanici onaylayinca yazilir.
  autostart: boolean
  firstRunDone: boolean
}

export const DEFAULT_SETTINGS: Settings = {
  version: 1,
  skeleton: 'sakin',
  keywords: [],
  thresholds: DEFAULT_THRESHOLDS,
  eveningHour: 19,
  gameExceptions: ['opera', 'chrome', 'msedge', 'firefox', 'brave', 'vlc', 'mpv', 'mpc-hc64', 'explorer'],
  hotkeys: { hidden: 'Ctrl+Alt+H', nextProfile: 'Ctrl+Alt+P', focusPanel: 'Ctrl+Alt+G' },
  autostart: false,
  firstRunDone: false,
}

const SKELETON_IDS: readonly SkeletonId[] = ['sakin', 'kokpit', 'sicak']

type Source = Record<string, unknown>
const asObject = (v: unknown): Source => (typeof v === 'object' && v !== null && !Array.isArray(v) ? (v as Source) : {})
const positive = (v: unknown, fallback: number) => (typeof v === 'number' && Number.isFinite(v) && v > 0 ? v : fallback)
const text = (v: unknown, fallback: string) => (typeof v === 'string' && v.length > 0 ? v : fallback)
const texts = (v: unknown, fallback: string[]) =>
  Array.isArray(v) ? v.filter((x): x is string => typeof x === 'string' && x.trim().length > 0) : fallback
const flag = (v: unknown, fallback: boolean) => (typeof v === 'boolean' ? v : fallback)

// Diskten gelen (eski surum ya da eksik) ayarlari alan alan varsayilanlarla tamamlar; yanlis tipler varsayilana
// duser, bilinmeyen alanlar atilir (inceleme M3: eksik bir esik alani NaN uretiyordu).
export function withDefaults(loaded: unknown): Settings {
  const s = asObject(loaded)
  const d = DEFAULT_SETTINGS
  const th = asObject(s.thresholds)
  const hk = asObject(s.hotkeys)
  const hour = s.eveningHour
  return {
    version: 1,
    skeleton: SKELETON_IDS.includes(s.skeleton as SkeletonId) ? (s.skeleton as SkeletonId) : d.skeleton,
    keywords: texts(s.keywords, d.keywords),
    thresholds: {
      warnMs: positive(th.warnMs, d.thresholds.warnMs),
      oldMs: positive(th.oldMs, d.thresholds.oldMs),
      ttlMs: positive(th.ttlMs, d.thresholds.ttlMs),
    },
    eveningHour: typeof hour === 'number' && Number.isInteger(hour) && hour >= 0 && hour <= 23 ? hour : d.eveningHour,
    gameExceptions: texts(s.gameExceptions, d.gameExceptions),
    hotkeys: {
      hidden: text(hk.hidden, d.hotkeys.hidden),
      nextProfile: text(hk.nextProfile, d.hotkeys.nextProfile),
      focusPanel: text(hk.focusPanel, d.hotkeys.focusPanel),
    },
    autostart: flag(s.autostart, d.autostart),
    firstRunDone: flag(s.firstRunDone, d.firstRunDone),
  }
}
