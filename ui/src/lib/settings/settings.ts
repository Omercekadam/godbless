import { sanitizeFrames, type Frame } from '../photos/frame'
import { sanitizeOrder } from '../photos/order'
import { DEFAULT_THRESHOLDS, type Thresholds } from '../notifications/board'
import { DEFAULT_SYSTEM_THRESHOLDS, type SystemThresholds } from '../system/system'
import type { UsageSource } from '../usage/usage'
import { SKELETON_IDS, type SkeletonId } from '../theme/types'

export type Settings = {
  version: 1
  skeleton: SkeletonId
  keywords: string[]
  thresholds: Thresholds
  eveningHour: number
  gameExceptions: string[]
  hotkeys: { hidden: string; nextProfile: string; focusPanel: string; quickNote: string }
  systemThresholds: SystemThresholds
  // Zamanlayici bitince kisa ses (istege bagli; varsayilan kapali: sessizlik testi).
  timerSound: boolean
  // Ozel tema (spec 8.4); null: secili iskeletin kendi renkleri. Profil kendi temasini secebilir.
  themeId: string | null
  // Yeni fazin modulleri var olan profillere bir kez eklenir (2: Faz 2, 3: Faz 3).
  modulesVersion: number
  // Kayit defterine ancak ilk acilista kullanici onaylayinca yazilir.
  autostart: boolean
  firstRunDone: boolean
  // Ozel arka plan (CarPlay/Cam temalari): karartma yuzdesi 0-70 ve gorseli silmeden gizleme.
  backgroundDim: number
  backgroundOn: boolean
  // Cam temasinda kartlarin saydamligi, 0-100; 0 eski (buzlu) gorunum.
  glassClarity: number
  // Soz kartinin cevresinde kapak renginde, muzige atan isik.
  lyricsGlow: boolean
  // Saat kartinda hava durumu icin sehir; bos: kapali.
  weatherCity: string
  // Yeni surum kendiliginden denetlenip insin (kurulum yine kullanici basinca).
  autoUpdate: boolean
  // Fotograf karti: kac dakikada bir degissin (0: sabit) ve en son gosterilen.
  photoMinutes: number
  photoId: string
  // Fotograf basina kartta gorunen yer.
  photoFrames: Record<string, Frame>
  // Elle verilen sira; listede olmayanlar (yeni eklenenler) sona gelir.
  photoOrder: string[]
  // Takvimde resmi tatiller ve ozel gunler.
  specialDays: boolean
  // Claude Code'un panele erisimi: gorme kapaliysa digerleri de kapalidir.
  aiRead: boolean
  aiWrite: boolean
  aiDelete: boolean
  // Kullanim karti: secili kaynak ve L boyda ikisini birden gosterme.
  usageSource: UsageSource
  usageBoth: boolean
  // Yenilikler ekrani en son hangi surumde goruldu; bos: hic.
  seenVersion: string
}

export const DEFAULT_SETTINGS: Settings = {
  version: 1,
  skeleton: 'sakin',
  keywords: [],
  thresholds: DEFAULT_THRESHOLDS,
  eveningHour: 19,
  gameExceptions: ['opera', 'chrome', 'msedge', 'firefox', 'brave', 'vlc', 'mpv', 'mpc-hc64', 'explorer'],
  hotkeys: { hidden: 'Ctrl+Alt+H', nextProfile: 'Ctrl+Alt+P', focusPanel: 'Ctrl+Alt+G', quickNote: 'Ctrl+Alt+N' },
  systemThresholds: DEFAULT_SYSTEM_THRESHOLDS,
  timerSound: false,
  themeId: null,
  modulesVersion: 7,
  autostart: false,
  firstRunDone: false,
  backgroundDim: 35,
  backgroundOn: true,
  glassClarity: 0,
  lyricsGlow: true,
  weatherCity: '',
  autoUpdate: true,
  photoMinutes: 15,
  photoId: '',
  photoFrames: {},
  photoOrder: [],
  specialDays: true,
  aiRead: false,
  aiWrite: false,
  aiDelete: false,
  usageSource: 'claude',
  usageBoth: true,
  seenVersion: '',
}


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
  const st = asObject(s.systemThresholds)
  const ds = d.systemThresholds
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
      quickNote: text(hk.quickNote, d.hotkeys.quickNote),
    },
    systemThresholds: {
      cpuPct: positive(st.cpuPct, ds.cpuPct),
      cpuHoldSec: positive(st.cpuHoldSec, ds.cpuHoldSec),
      ramPct: positive(st.ramPct, ds.ramPct),
      gpuTempC: positive(st.gpuTempC, ds.gpuTempC),
    },
    timerSound: flag(s.timerSound, d.timerSound),
    themeId: typeof s.themeId === 'string' && s.themeId ? s.themeId : null,
    // Eski ayar dosyasinda alan yoksa Faz 1 kaydidir: modul eklemesi bir kez yapilir.
    modulesVersion: typeof s.modulesVersion === 'number' ? s.modulesVersion : loaded === null || loaded === undefined ? d.modulesVersion : 1,
    autostart: flag(s.autostart, d.autostart),
    firstRunDone: flag(s.firstRunDone, d.firstRunDone),
    backgroundDim:
      typeof s.backgroundDim === 'number' && Number.isFinite(s.backgroundDim) ? Math.min(70, Math.max(0, Math.round(s.backgroundDim))) : d.backgroundDim,
    backgroundOn: flag(s.backgroundOn, d.backgroundOn),
    glassClarity:
      typeof s.glassClarity === 'number' && Number.isFinite(s.glassClarity) ? Math.min(100, Math.max(0, Math.round(s.glassClarity))) : d.glassClarity,
    lyricsGlow: flag(s.lyricsGlow, d.lyricsGlow),
    weatherCity: typeof s.weatherCity === 'string' ? s.weatherCity.trim().slice(0, 60) : d.weatherCity,
    autoUpdate: flag(s.autoUpdate, d.autoUpdate),
    photoMinutes: [0, 1, 5, 15, 60].includes(s.photoMinutes as number) ? (s.photoMinutes as number) : d.photoMinutes,
    photoId: typeof s.photoId === 'string' ? s.photoId.slice(0, 24) : d.photoId,
    photoFrames: sanitizeFrames(s.photoFrames),
    photoOrder: sanitizeOrder(s.photoOrder),
    specialDays: flag(s.specialDays, d.specialDays),
    aiRead: s.aiRead === true,
    aiWrite: s.aiRead === true && s.aiWrite === true,
    aiDelete: s.aiRead === true && s.aiDelete === true,
    usageSource: s.usageSource === 'antigravity' ? 'antigravity' : 'claude',
    usageBoth: flag(s.usageBoth, d.usageBoth),
    seenVersion: typeof s.seenVersion === 'string' && /^\d+\.\d+\.\d+$/.test(s.seenVersion) ? s.seenVersion : '',
  }
}
