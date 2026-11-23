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

// Diskten gelen (eski surum ya da eksik) ayarlari varsayilanlarla tamamlar; bilinmeyen alanlari atar.
export function withDefaults(loaded: unknown): Settings {
  const source = typeof loaded === 'object' && loaded !== null ? (loaded as Record<string, unknown>) : {}
  const result = { ...DEFAULT_SETTINGS } as Record<string, unknown>
  for (const key of Object.keys(DEFAULT_SETTINGS)) {
    if (key in source && source[key] !== undefined && source[key] !== null) result[key] = source[key]
  }
  result.version = 1
  return result as Settings
}
