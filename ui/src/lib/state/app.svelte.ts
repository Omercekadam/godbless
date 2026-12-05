import type { Bridge } from '../bridge/client'
import type { EventMap, MediaState, PerfModeName, Screen } from '../bridge/types'
import {
  applySnapshot,
  applyTick,
  cardKey,
  createBoard,
  dismiss,
  sweep,
  type Card,
} from '../notifications/board'
import { parseNotification } from '../notifications/parse'
import {
  buildView,
  DEFAULT_RULES,
  keywordMatcher,
  setPriority as setRulePriority,
  type BoardView,
  type Priority,
  type Rules,
} from '../notifications/rules'
import {
  activeProfile,
  defaultProfiles,
  nextProfile,
  onGameState,
  selectProfile as selectProfileIn,
  toShellApply,
  type ModuleId,
  type ModuleSize,
  type Profile,
  type ProfilesState,
  MAX_PROFILES,
} from '../profiles/profiles'
import {
  acknowledge,
  addSnooze,
  cancel,
  EMPTY_REMINDERS,
  isSnoozed,
  nextAt,
  snoozeFor,
  snoozeUntil,
  tick as tickReminderState,
  type Reminders,
  type Snooze,
  type SnoozeChoice,
} from '../reminders/reminders'
import type { Persist } from '../settings/persist'
import { withDefaults, type Settings } from '../settings/settings'
import { applySkeleton } from '../theme/skeletons'
import { sanitizeProfiles, sanitizeReminders } from './sanitize'
import type { SkeletonId } from '../theme/types'

// Panelin tek durum deposu: kopru olaylarini isler, eylemleri komutlara cevirir, ayarlari kalici tutar (spec 5–7).

export type ReminderItem = { snooze: Snooze; card: Card | null }

export function createAppState(
  bridge: Bridge,
  persist: Persist,
  clock: () => number = () => Date.now(),
  root: HTMLElement = document.documentElement,
) {
  const state = $state({
    ready: false,
    view: 'panel' as 'panel' | 'settings',
    editing: false,
    board: createBoard(),
    rules: DEFAULT_RULES as Rules,
    reminders: EMPTY_REMINDERS as Reminders,
    profiles: null as ProfilesState | null,
    settings: withDefaults(null) as Settings,
    screens: [] as Screen[],
    media: {} as Record<string, MediaState>,
    arts: {} as Record<string, string>,
    perfMode: 'normal' as PerfModeName,
    hidden: readHidden(),
    rescue: false,
    autoPaused: false,
    // 'unknown': cekirdek henuz bildirmedi; uyari gosterilmez (inceleme M9).
    access: 'unknown' as EventMap['notifications.access']['status'] | 'unknown',
    shellVisible: true,
    restoredFromBackup: false,
    hotkeyStatus: { hidden: true, nextProfile: true, focusPanel: true },
    gameActive: false,
    now: clock(),
  })

  let loaded = false
  const queue: (() => void)[] = []
  const offs: (() => void)[] = []
  const timers: ReturnType<typeof setTimeout>[] = []
  let reminderTimer: ReturnType<typeof setTimeout> | null = null
  let resolveScreens: () => void = () => {}
  const screensReady = new Promise<void>((resolve) => (resolveScreens = resolve))

  const matcher = () => keywordMatcher(state.settings.keywords)
  const whenLoaded = (fn: () => void) => (loaded ? fn() : queue.push(fn))

  // --- kalicilik ---
  const saveProfiles = () => state.profiles && persist.save('profiles', state.profiles)
  const saveRules = () => persist.save('rules', state.rules)
  const saveReminders = () => persist.save('snoozes', state.reminders)
  const saveSettings = () => persist.save('settings', state.settings)

  // --- profil ---
  function applyProfile() {
    if (!state.profiles) return
    const profile = activeProfile(state.profiles)
    let placement = toShellApply(profile)
    // Kurtarma (inceleme I2): ekrani kaybolan panel tepsiden "Ayarlar" ile istenince ana ekranda gecici acilir;
    // kullanici var olan bir ekran secene ya da ayarlari kapatana kadar. Kendiliginden ekran degistirmez (spec 5.3).
    if (state.rescue && !state.screens.some((s) => s.id === profile.screenId)) {
      const primary = state.screens.find((s) => s.primary) ?? state.screens[0]
      if (primary) placement = { screenId: primary.id, layout: 'full', edge: profile.edge, width: profile.width }
    }
    if (placement) bridge.send('shell.apply', placement)
    bridge.send('perf.setMode', { mode: profile.perfMode })
    bridge.send('tray.setProfiles', {
      items: state.profiles.items.map((p) => ({ id: p.id, name: p.name })),
      activeId: state.profiles.activeId,
    })
  }

  function setProfiles(next: ProfilesState) {
    const changed = next.activeId !== state.profiles?.activeId
    state.profiles = next
    saveProfiles()
    if (changed) applyProfile()
  }

  // --- hatirlatmalar ---
  function scheduleReminders() {
    if (reminderTimer) clearTimeout(reminderTimer)
    reminderTimer = null
    const at = nextAt(state.reminders)
    if (at === null) return
    reminderTimer = setTimeout(evaluateReminders, Math.min(Math.max(0, at - clock()), 2_147_000_000))
  }

  function evaluateReminders() {
    const next = tickReminderState(state.reminders, clock())
    if (next !== state.reminders) {
      state.reminders = next
      saveReminders()
    }
    scheduleReminders()
  }

  function minuteTick() {
    state.now = clock()
    state.board = sweep(state.board, state.now, state.settings.thresholds)
    evaluateReminders()
  }

  function scheduleMinute() {
    const first = setTimeout(
      () => {
        minuteTick()
        timers.push(setInterval(minuteTick, 60_000) as unknown as ReturnType<typeof setTimeout>)
      },
      60_000 - (clock() % 60_000),
    )
    timers.push(first)
  }

  // --- olaylar ---
  function subscribe() {
    offs.push(
      bridge.on('display.changed', (d) => {
        state.screens = d.screens
        resolveScreens()
      }),
      bridge.on('notifications.access', (d) => (state.access = d.status)),
      bridge.on('notifications.snapshot', (d) =>
        whenLoaded(() => {
          // 24 sa'ten eski bildirimler acilista bir dakikaligina bile gorunmesin (inceleme M5).
          state.now = clock()
          state.board = sweep(applySnapshot(state.board, d.items, matcher()), state.now, state.settings.thresholds)
        }),
      ),
      bridge.on('notifications.tick', (d) =>
        whenLoaded(() => {
          state.now = clock()
          // Ertelenmis sohbete yeni mesaj: erteleme iptal, kart yeni sayacla doner (gozden gecirme 4).
          let reminders = state.reminders
          for (const n of d.added) reminders = cancel(reminders, cardKey(n.app, parseNotification(n).conversation))
          if (reminders !== state.reminders && (reminders.pending.length !== state.reminders.pending.length || reminders.due.length !== state.reminders.due.length)) {
            state.reminders = reminders
            saveReminders()
            scheduleReminders()
          }
          state.board = applyTick(state.board, d, state.now, matcher())
        }),
      ),
      bridge.on('game.state', (d) =>
        whenLoaded(() => {
          state.gameActive = d.active
          // "Otomatik gecisi duraklat" aciksa oyun algilama profili degistirmez (inceleme I1, spec 5.6).
          if (state.profiles && !state.autoPaused) setProfiles(onGameState(state.profiles, d.active))
        }),
      ),
      bridge.on('perf.mode', (d) => {
        state.perfMode = d.mode
        root.classList.toggle('game-mode', d.mode === 'game')
      }),
      bridge.on('auto.paused', (d) => {
        state.autoPaused = d.paused
        whenLoaded(() => {
          if (!state.profiles) return
          // Duraklatinca otomatik gecis geri alinir; devam edince oyun suruyorsa yeniden uygulanir.
          if (d.paused) setProfiles(onGameState(state.profiles, false))
          else if (state.gameActive) setProfiles(onGameState(state.profiles, true))
        })
      }),
      bridge.on('shell.status', (d) => (state.shellVisible = d.visible)),
      bridge.on('shell.dropped', (d) =>
        whenLoaded(() => {
          if (!state.profiles) return
          const activeId = state.profiles.activeId
          state.profiles = {
            ...state.profiles,
            items: state.profiles.items.map((p) => (p.id === activeId ? { ...p, screenId: d.screenId, edge: d.edge } : p)),
          }
          saveProfiles()
          applyProfile()
        }),
      ),
      bridge.on('hotkey.pressed', (d) =>
        whenLoaded(() => {
          if (d.action === 'hidden') toggleHidden()
          else if (state.profiles) setProfiles(nextProfile(state.profiles))
        }),
      ),
      bridge.on('hotkeys.status', (d) => (state.hotkeyStatus = d)),
      bridge.on('tray.action', (d) =>
        whenLoaded(() => {
          if (d.action === 'hidden') toggleHidden()
          else if (d.action === 'settings') {
            state.view = 'settings'
            if (!state.shellVisible) {
              state.rescue = true
              applyProfile()
            }
          }
          else if (d.id) selectProfile(d.id)
        }),
      ),
      // Cikis: bekleyen kayitlar hemen gonderilir, sonra cekirdege cevap verilir (inceleme M6).
      bridge.on('app.exiting', () => {
        persist.flush()
        bridge.send('app.exitReady', {})
      }),
      bridge.on('power.resumed', () =>
        whenLoaded(() => {
          // Uykudan uyanma: saat sicramis olabilir (gozden gecirme 3).
          state.now = clock()
          state.board = sweep(state.board, state.now, state.settings.thresholds)
          evaluateReminders()
        }),
      ),
      bridge.on('media.state', (d) => (state.media = { ...state.media, [d.sessionId]: d })),
      bridge.on('media.removed', (d) => {
        const rest = { ...state.media }
        delete rest[d.sessionId]
        state.media = rest
      }),
      bridge.on('media.art', (d) => (state.arts = { ...state.arts, [d.sessionId]: d.dataUrl })),
    )
  }

  // --- yasam dongusu ---
  async function start() {
    subscribe()
    bridge.send('ui.ready', {})
    const [settings, profiles, rules, snoozes] = await Promise.all([
      persist.load<unknown>('settings'),
      persist.load<ProfilesState>('profiles'),
      persist.load<Rules>('rules'),
      persist.load<Reminders>('snoozes'),
    ])
    await screensReady

    state.settings = withDefaults(settings.value)
    const cleanProfiles = sanitizeProfiles(profiles.value)
    state.profiles = cleanProfiles ?? defaultProfiles(state.screens)
    state.rules = isRules(rules.value) ? rules.value : DEFAULT_RULES
    state.reminders = sanitizeReminders(snoozes.value) ?? EMPTY_REMINDERS
    state.restoredFromBackup = [settings, profiles, rules, snoozes].some((r) => r.restoredFromBackup)
    if (!cleanProfiles) saveProfiles()

    applySkeleton(root, state.settings.skeleton)
    applyProfile()
    bridge.send('hotkeys.set', { ...state.settings.hotkeys })
    bridge.send('game.setExceptions', { processes: [...state.settings.gameExceptions] })
    if (state.settings.firstRunDone) bridge.send('autostart.set', { enabled: state.settings.autostart })
    bridge.send('tray.setHidden', { on: state.hidden })

    loaded = true
    for (const fn of queue.splice(0)) fn()
    state.now = clock()
    evaluateReminders()
    scheduleMinute()
    state.ready = true
  }

  function destroy() {
    for (const off of offs.splice(0)) off()
    for (const t of timers.splice(0)) {
      clearTimeout(t)
      clearInterval(t)
    }
    if (reminderTimer) clearTimeout(reminderTimer)
  }

  // --- eylemler ---
  function dismissCard(key: string) {
    state.board = dismiss(state.board, key)
    const next = acknowledge(state.reminders, key)
    if (next.due.length !== state.reminders.due.length) {
      state.reminders = next
      saveReminders()
    }
  }

  function openCard(key: string) {
    const aumid = state.board.cards.get(key)?.aumid
    if (aumid) bridge.send('app.focus', { aumid })
    dismissCard(key)
  }

  function setPriority(key: string, priority: Priority) {
    state.rules = setRulePriority(state.rules, key, priority)
    saveRules()
  }

  function snooze(key: string, choice: SnoozeChoice) {
    const card = state.board.cards.get(key)
    if (!card) return
    // eslint-disable-next-line svelte/prefer-svelte-reactivity -- gecici hesap, durum degil
    const until = snoozeUntil(choice, new Date(clock()), state.settings.eveningHour)
    state.reminders = addSnooze(state.reminders, snoozeFor(card, until))
    saveReminders()
    scheduleReminders()
  }

  function toggleHidden() {
    state.hidden = !state.hidden
    writeHidden(state.hidden)
    bridge.send('tray.setHidden', { on: state.hidden })
  }

  // Ayarlardan cikis: ekran bulunamadigi icin acilan kurtarma gorunumu biter, profil yeniden uygulanir.
  function closeSettings() {
    state.view = 'panel'
    if (!state.rescue) return
    state.rescue = false
    applyProfile()
  }

  function selectProfile(id: string) {
    if (state.profiles) setProfiles(selectProfileIn(state.profiles, id))
  }

  function updateSettings(patch: Partial<Settings>) {
    state.settings = { ...state.settings, ...patch }
    saveSettings()
  }

  function updateProfiles(next: ProfilesState) {
    state.profiles = next
    saveProfiles()
    applyProfile()
  }

  // --- ayarlar (Gorev 17) ---
  function setSkeleton(id: SkeletonId) {
    updateSettings({ skeleton: id })
    applySkeleton(root, id)
  }

  function setExceptions(processes: string[]) {
    updateSettings({ gameExceptions: processes })
    bridge.send('game.setExceptions', { processes: [...processes] })
  }

  function setHotkeys(hotkeys: Settings['hotkeys']) {
    updateSettings({ hotkeys })
    bridge.send('hotkeys.set', { ...hotkeys })
  }

  function setAutostart(enabled: boolean) {
    updateSettings({ autostart: enabled })
    bridge.send('autostart.set', { enabled })
  }

  // Windows ile baslama kayit defterine ancak kullanici ilk acilisi bitirince yazilir.
  function finishFirstRun(keywords: string[], autostart: boolean) {
    updateSettings({ keywords, autostart, firstRunDone: true })
    bridge.send('autostart.set', { enabled: autostart })
  }

  const keyboard = (want: boolean) => bridge.send('shell.keyboard', { want })
  const identify = () => bridge.send('shell.identify', {})
  const startDrag = () => bridge.send('shell.dragStart', {})
  const openNotificationSettings = () => bridge.send('system.openNotificationSettings', {})

  // --- profil ve modul duzenleme (Gorev 17) ---
  function updateProfile(id: string, patch: Partial<Profile>) {
    if (!state.profiles) return
    updateProfiles({ ...state.profiles, items: state.profiles.items.map((p) => (p.id === id ? { ...p, ...patch } : p)) })
  }

  function addProfile() {
    if (!state.profiles || state.profiles.items.length >= MAX_PROFILES) return
    const base = activeProfile(state.profiles)
    let n = state.profiles.items.length + 1
    while (state.profiles.items.some((p) => p.id === `profil-${n}`)) n++
    const copy: Profile = { ...base, id: `profil-${n}`, name: `${base.name} kopya`.slice(0, 40), modules: [...base.modules] }
    updateProfiles({ ...state.profiles, items: [...state.profiles.items, copy] })
  }

  // Son profil silinemez; silinen profil aktif ya da oyun profiliyse ilk kalan profile gecilir.
  function deleteProfile(id: string) {
    if (!state.profiles || state.profiles.items.length <= 1) return
    const items = state.profiles.items.filter((p) => p.id !== id)
    if (items.length === state.profiles.items.length) return
    updateProfiles({
      ...state.profiles,
      items,
      activeId: state.profiles.activeId === id ? items[0].id : state.profiles.activeId,
      gameProfileId: state.profiles.gameProfileId === id ? items[0].id : state.profiles.gameProfileId,
      previousId: null,
    })
  }

  function setGameProfile(id: string) {
    if (state.profiles) updateProfiles({ ...state.profiles, gameProfileId: id })
  }

  function reorderModules(from: number, to: number) {
    if (!state.profiles) return
    const profile = activeProfile(state.profiles)
    const modules = [...profile.modules]
    const [moved] = modules.splice(from, 1)
    if (!moved) return
    modules.splice(to, 0, moved)
    updateProfile(profile.id, { modules })
  }

  function cycleModuleSize(moduleId: ModuleId) {
    if (!state.profiles) return
    const profile = activeProfile(state.profiles)
    const order: ModuleSize[] = ['s', 'm', 'l']
    updateProfile(profile.id, {
      modules: profile.modules.map((m) => (m.id === moduleId ? { ...m, size: order[(order.indexOf(m.size) + 1) % 3] } : m)),
    })
  }

  function mediaCommand(action: 'playPause' | 'next' | 'previous', sessionId: string) {
    bridge.send('media.command', { action, sessionId })
  }

  function focusApp(aumid: string) {
    if (aumid) bridge.send('app.focus', { aumid })
  }

  // --- gorunumler ---
  function visibleCards(): Card[] {
    const due = state.reminders.due.map((s) => s.key)
    return [...state.board.cards.values()].filter((c) => !due.includes(c.key) && !isSnoozed(state.reminders, c.key))
  }

  function boardView(): BoardView {
    return buildView(visibleCards(), state.rules, state.now, state.settings.thresholds)
  }

  function reminderItems(): ReminderItem[] {
    return state.reminders.due.map((snooze) => ({ snooze, card: state.board.cards.get(snooze.key) ?? null }))
  }

  return {
    state,
    start,
    destroy,
    openCard,
    dismissCard,
    setPriority,
    snooze,
    toggleHidden,
    closeSettings,
    selectProfile,
    updateSettings,
    updateProfiles,
    mediaCommand,
    focusApp,
    setSkeleton,
    setExceptions,
    setHotkeys,
    setAutostart,
    finishFirstRun,
    keyboard,
    identify,
    startDrag,
    openNotificationSettings,
    updateProfile,
    addProfile,
    deleteProfile,
    setGameProfile,
    reorderModules,
    cycleModuleSize,
    visibleCards,
    boardView,
    reminderItems,
    bridge,
  }
}

export type AppState = ReturnType<typeof createAppState>

// Gizli mod yalnizca bu acilis boyunca korunur (sessionStorage): arayuz yeniden yuklenince (WebView2 cokmesi)
// kendiliginden kapanmaz; uygulama yeniden acilinca yine kapali baslar (spec 6.8, inceleme I4).
const HIDDEN_KEY = 'godbless.hidden'

function readHidden(): boolean {
  try {
    return sessionStorage.getItem(HIDDEN_KEY) === '1'
  } catch {
    return false
  }
}

function writeHidden(on: boolean) {
  try {
    sessionStorage.setItem(HIDDEN_KEY, on ? '1' : '0')
  } catch {
    // depolama yoksa gizli mod yalnizca bellekte kalir
  }
}

function isRules(value: unknown): value is Rules {
  const v = value as Rules | null
  return !!v && typeof v.byKey === 'object' && v.byKey !== null && Array.isArray(v.keywords)
}

