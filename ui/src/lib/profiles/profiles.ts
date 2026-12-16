import type { CommandMap, Edge, Layout, PerfModeName, Screen } from '../bridge/types'

// Profiller (spec 5.4): hangi ekranda, hangi duzende, hangi modullerle ve hangi performans modunda.

export type ModuleId = 'clock' | 'notifications' | 'media' | 'system' | 'network' | 'timer' | 'cards' | 'audio' | 'shortcuts' | 'notes' | 'claude' | 'lyrics' | 'habits' | 'calendar' | 'spectrum' | 'photo'

export const MODULE_IDS: readonly ModuleId[] = ['clock', 'notifications', 'media', 'lyrics', 'spectrum', 'system', 'network', 'timer', 'notes', 'cards', 'habits', 'calendar', 'photo', 'audio', 'shortcuts', 'claude']

export const MODULE_NAMES: Record<ModuleId, string> = {
  clock: 'Saat',
  notifications: 'Bildirimler',
  media: 'Medya',
  lyrics: 'Şarkı sözleri',
  system: 'Sistem',
  network: 'Ağ',
  timer: 'Zamanlayıcı',
  cards: 'Görevler',
  notes: 'Notlar',
  claude: 'Claude kullanımı',
  audio: 'Ses',
  shortcuts: 'Kısayollar',
  habits: 'Günlük takip',
  calendar: 'Takvim',
  spectrum: 'Ses spektrumu',
  photo: 'Fotoğraf',
}
export type ModuleSize = 's' | 'm' | 'l'

// Tepsi menusu en fazla 20 profil kabul eder (TraySetProfilesCommand); fazlasinda tepsi sessizce guncellenmez (inceleme M16).
export const MAX_PROFILES = 20

export type Profile = {
  id: string
  name: string
  perfMode: PerfModeName
  layout: Layout
  screenId: string | null
  edge: Edge
  width: number
  // col: tam duzende sutun (0'dan); yoksa DEFAULT_COLUMN.
  modules: { id: ModuleId; size: ModuleSize; col?: number }[]
  // Profil basina tema (spec 8.4); null: genel tema.
  themeId: string | null
}

export type ProfilesState = {
  activeId: string
  gameProfileId: string
  previousId: string | null
  items: Profile[]
}

export function defaultProfiles(screens: Screen[]): ProfilesState {
  const screen = screens.find((s) => !s.primary) ?? screens.find((s) => s.primary) ?? screens[0]
  const screenId = screen?.id ?? null
  return {
    activeId: 'calisma',
    gameProfileId: 'oyun',
    previousId: null,
    items: [
      {
        id: 'calisma',
        name: 'Çalışma',
        perfMode: 'normal',
        layout: 'full',
        screenId,
        edge: 'right',
        width: 400,
        // Uc sutun (kullanicinin duzeni, 2026-12-16); dar ekranda sutunlar birlesir (columnOf).
        modules: [
          { id: 'notifications', size: 'm', col: 0 },
          { id: 'habits', size: 'm', col: 0 },
          { id: 'calendar', size: 'm', col: 0 },
          { id: 'photo', size: 'm', col: 0 },
          { id: 'timer', size: 's', col: 0 },
          { id: 'claude', size: 'm', col: 0 },
          { id: 'clock', size: 'm', col: 1 },
          { id: 'shortcuts', size: 's', col: 1 },
          { id: 'cards', size: 'm', col: 1 },
          { id: 'notes', size: 'm', col: 1 },
          { id: 'media', size: 'm', col: 2 },
          { id: 'lyrics', size: 'm', col: 2 },
          { id: 'spectrum', size: 'm', col: 2 },
          { id: 'system', size: 'm', col: 2 },
          { id: 'network', size: 'm', col: 2 },
          { id: 'audio', size: 'm', col: 2 },
        ],
        themeId: null,
      },
      {
        id: 'oyun',
        name: 'Oyun',
        perfMode: 'game',
        layout: 'strip',
        screenId,
        edge: 'right',
        width: 400,
        modules: [
          { id: 'clock', size: 's' },
          { id: 'notifications', size: 'l' },
          { id: 'media', size: 's' },
          { id: 'lyrics', size: 's' },
          { id: 'system', size: 's' },
          { id: 'claude', size: 's' },
        ],
        themeId: null,
      },
    ],
  }
}

export function activeProfile(s: ProfilesState): Profile {
  return s.items.find((p) => p.id === s.activeId) ?? s.items[0]
}

// Elle secim, oyun sirasinda yapilsa bile oyun bitisindeki geri donusu iptal eder.
export function selectProfile(s: ProfilesState, id: string): ProfilesState {
  if (!s.items.some((p) => p.id === id)) return s
  return { ...s, activeId: id, previousId: null }
}

export function nextProfile(s: ProfilesState): ProfilesState {
  const index = s.items.findIndex((p) => p.id === s.activeId)
  return selectProfile(s, s.items[(index + 1) % s.items.length].id)
}

export function onGameState(s: ProfilesState, active: boolean): ProfilesState {
  if (active) {
    if (s.activeId === s.gameProfileId || !s.items.some((p) => p.id === s.gameProfileId)) return s
    return { ...s, previousId: s.activeId, activeId: s.gameProfileId }
  }
  if (s.activeId !== s.gameProfileId || s.previousId === null) return s
  return { ...s, activeId: s.previousId, previousId: null }
}

// Oyun modu elle (kullanici karari, 2026-12-06): oyun profiline gecer; kapatinca onceki profile ya da
// oyun profili disindaki ilk profile doner. Otomatik oyun algilama yok.
export function setGameMode(s: ProfilesState, on: boolean): ProfilesState {
  if (on) return onGameState(s, true)
  if (s.activeId !== s.gameProfileId) return s
  const back = (s.previousId && s.items.some((p) => p.id === s.previousId) ? s.previousId : null)
    ?? s.items.find((p) => p.id !== s.gameProfileId)?.id
    ?? null
  return back ? { ...s, activeId: back, previousId: null } : s
}

export function toShellApply(p: Profile): CommandMap['shell.apply'] | null {
  if (p.screenId === null) return null
  return { screenId: p.screenId, layout: p.layout, edge: p.edge, width: p.width }
}

// Faz 2 modullerini Faz 1'den kalan profillere bir kez ekler: tam duzene sistem, ag, zamanlayici ve kartlar;
// serite yalnizca sistem (kartlar seritte gorunmez, spec 7).
export function addFaz2Modules(s: ProfilesState): ProfilesState {
  return {
    ...s,
    items: s.items.map((p) => {
      const wanted: Profile['modules'] =
        p.layout === 'full'
          ? [
              { id: 'system', size: 's' },
              { id: 'network', size: 's' },
              { id: 'timer', size: 's' },
              { id: 'cards', size: 'l' },
            ]
          : [{ id: 'system', size: 's' }]
      const missing = wanted.filter((w) => !p.modules.some((m) => m.id === w.id))
      return missing.length ? { ...p, modules: [...p.modules, ...missing] } : p
    }),
  }
}

export function toggleModule(p: Profile, id: ModuleId): Profile {
  return p.modules.some((m) => m.id === id)
    ? { ...p, modules: p.modules.filter((m) => m.id !== id) }
    : { ...p, modules: [...p.modules, { id, size: 's' }] }
}

// Faz 3 modulleri (ses, kisayollar) yalnizca tam duzene bir kez eklenir; kisayollar seritte gorunmez.
export function addFaz3Modules(s: ProfilesState): ProfilesState {
  return {
    ...s,
    items: s.items.map((p) => {
      if (p.layout !== 'full') return p
      const wanted: Profile['modules'] = [
        { id: 'audio', size: 'm' },
        { id: 'shortcuts', size: 'm' },
      ]
      const missing = wanted.filter((w) => !p.modules.some((m) => m.id === w.id))
      return missing.length ? { ...p, modules: [...p.modules, ...missing] } : p
    }),
  }
}

// --- Faz 4: sutunlu tam duzen ---

// Tam duzende her sutun ekrani yukaridan asagi doldurur; "buyuyen" moduller kalan yeri paylasir, digerleri icerigi kadar.
export const GROWS: readonly ModuleId[] = ['notifications', 'notes', 'cards', 'shortcuts', 'audio', 'photo']

export const DEFAULT_COLUMN: Record<ModuleId, number> = {
  notifications: 0,
  claude: 0,
  timer: 0,
  habits: 0,
  calendar: 0,
  notes: 1,
  cards: 1,
  shortcuts: 1,
  spectrum: 1,
  photo: 1,
  media: 2,
  lyrics: 2,
  clock: 2,
  system: 2,
  network: 2,
  audio: 2,
}

export const columnCount = (width: number) => (width >= 1400 ? 3 : width >= 820 ? 2 : 1)

export function columnOf(m: { id: ModuleId; col?: number }, count: number): number {
  return Math.min(Math.max(0, m.col ?? DEFAULT_COLUMN[m.id]), count - 1)
}

// Modulu bir sutuna tasir; beforeId verilirse onun onune, yoksa sutunun sonuna. col < 0: sutun degismez (serit).
export function placeModule(p: Profile, id: ModuleId, col: number, beforeId: ModuleId | null): Profile {
  const moving = p.modules.find((m) => m.id === id)
  if (!moving || id === beforeId) return p
  const rest = p.modules.filter((m) => m.id !== id)
  const moved = col < 0 ? moving : { ...moving, col }
  const at = beforeId ? rest.findIndex((m) => m.id === beforeId) : -1
  return { ...p, modules: at < 0 ? [...rest, moved] : [...rest.slice(0, at), moved, ...rest.slice(at)] }
}

// Faz 4 modulleri bir kez: notlar tam duzene, Claude kullanimi her profile.
export function addFaz4Modules(s: ProfilesState): ProfilesState {
  return {
    ...s,
    items: s.items.map((p) => {
      const wanted: Profile['modules'] =
        p.layout === 'full' ? [{ id: 'notes', size: 'm' }, { id: 'claude', size: 's' }] : [{ id: 'claude', size: 's' }]
      const missing = wanted.filter((w) => !p.modules.some((m) => m.id === w.id))
      return missing.length ? { ...p, modules: [...p.modules, ...missing] } : p
    }),
  }
}

// Boyut kurali (v1.3): S tek satirlik ozet, M olagan gorunum, L buyuk/ayrintili. Seritte yer dar oldugu icin
// S ve M ozet kalir, L tam gorunumu acar.
export const isCompact = (layout: Profile['layout'], size: ModuleSize): boolean => size === 's' || (layout === 'strip' && size !== 'l')

// v1.3 oncesinde bu modullerde S ile M ayni gorunuyordu: S secili kalanlar M'ye cekilir, duzen degismez.
const S_WAS_M: readonly ModuleId[] = ['clock', 'media', 'system', 'network', 'timer', 'audio', 'claude', 'calendar', 'shortcuts']
export function keepOldSizes(s: ProfilesState): ProfilesState {
  return {
    ...s,
    items: s.items.map((p) =>
      ({ ...p, modules: p.modules.map((m) => (m.size === 's' && (p.layout === 'full' ? S_WAS_M.includes(m.id) : m.id === 'audio') ? { ...m, size: 'm' as const } : m)) }),
    ),
  }
}

// Yeni modulleri bir kez, yalnizca tam duzene ve bir dayanak modulun hemen arkasina (onun sutununa) ekler.
function addAfter(s: ProfilesState, anchor: ModuleId, ids: ModuleId[]): ProfilesState {
  return {
    ...s,
    items: s.items.map((p) => {
      if (p.layout !== 'full') return p
      const at = p.modules.findIndex((m) => m.id === anchor)
      const col = p.modules[at]?.col
      const missing = ids
        .filter((id) => !p.modules.some((m) => m.id === id))
        .map((id): Profile['modules'][number] => ({ id, size: 'm', ...(col !== undefined ? { col } : {}) }))
      const cut = at < 0 ? p.modules.length : at + 1
      return { ...p, modules: [...p.modules.slice(0, cut), ...missing, ...p.modules.slice(cut)] }
    }),
  }
}

export const addV12Modules = (s: ProfilesState) => addAfter(s, 'notifications', ['habits', 'calendar'])
// Fotograf eklenmez (gorselsiz bos dururdu); profil ayarindan acilir.
export const addV13Modules = (s: ProfilesState) => addAfter(s, 'cards', ['spectrum'])

// Sarki sozleri bir kez: medya modulu olan her profilde medyanin hemen arkasina (tamda M, seritte S).
export function addLyricsModule(s: ProfilesState): ProfilesState {
  return {
    ...s,
    items: s.items.map((p) => {
      const at = p.modules.findIndex((m) => m.id === 'media')
      if (at < 0 || p.modules.some((m) => m.id === 'lyrics')) return p
      const media = p.modules[at]
      const lyrics: Profile['modules'][number] = { id: 'lyrics', size: p.layout === 'full' ? 'm' : 's', ...(media.col !== undefined ? { col: media.col } : {}) }
      return { ...p, modules: [...p.modules.slice(0, at + 1), lyrics, ...p.modules.slice(at + 1)] }
    }),
  }
}
