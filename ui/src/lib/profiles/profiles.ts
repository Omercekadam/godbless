import type { CommandMap, Edge, Layout, PerfModeName, Screen } from '../bridge/types'

// Profiller (spec 5.4): hangi ekranda, hangi duzende, hangi modullerle ve hangi performans modunda.

export type ModuleId = 'clock' | 'notifications' | 'media' | 'system' | 'network' | 'timer' | 'cards' | 'audio' | 'shortcuts'

export const MODULE_IDS: readonly ModuleId[] = ['clock', 'notifications', 'media', 'system', 'network', 'timer', 'cards', 'audio', 'shortcuts']

export const MODULE_NAMES: Record<ModuleId, string> = {
  clock: 'Saat',
  notifications: 'Bildirimler',
  media: 'Medya',
  system: 'Sistem',
  network: 'Ağ',
  timer: 'Zamanlayıcı',
  cards: 'Kartlar',
  audio: 'Ses',
  shortcuts: 'Kısayollar',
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
  modules: { id: ModuleId; size: ModuleSize }[]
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
        // Tam izgarada 8 + 4 sutun; bildirimler iki satir, medya ve saat sagda alt alta.
        modules: [
          { id: 'notifications', size: 'l' },
          { id: 'media', size: 's' },
          { id: 'clock', size: 's' },
          { id: 'system', size: 's' },
          { id: 'network', size: 's' },
          { id: 'timer', size: 's' },
          { id: 'cards', size: 'l' },
          { id: 'audio', size: 'm' },
          { id: 'shortcuts', size: 'm' },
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
          { id: 'system', size: 's' },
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
