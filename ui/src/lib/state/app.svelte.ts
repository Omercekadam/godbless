import { rememberLyrics, type LyricsData } from '../media/lyrics'
import type { Bridge } from '../bridge/client'
import type { AiStatus, AntigravityUsage, AudioState, AudioTarget, BeatSourceStatus, ClaudeSession, ClaudeUsage, EventMap, ShortcutAction, MediaState, NetworkStats, PerfModeName, RawNotification, Screen, SystemStats, UpdateState } from '../bridge/types'
import { dayKey, type DayKey } from '../calendar/days'
import {
  addDated, addCard, addNote, rollDue, setDue, archiveOld, deleteCard, dropEmptyNote, isBlank, noteTitle, pinNote, updateNote, moveCard, restoreCard, sanitizeCards,
  setFlags, stampChanged, trashCard, trashed, updateCard, EMPTY_CARDS, type CardColor, type CardsState, type Column, type TaskCard,
} from '../cards/cards'
import { dropEmptyItems } from '../cards/checklist'
import { EMPTY_HISTORY, lastOwn, pruneHistory, remember, sanitizeHistory, versionsOf, type HistoryState, type Version } from '../cards/history'
import { runTool, type AiResult } from '../ai/tools'
import { BEFORE_NEWS, NEWS, newsBetween, parseNews, type News } from '../news/news'
import { shownSources } from '../usage/usage'
import { mark } from './marks'
import { addRepeat, EMPTY_REPEATS, removeRepeat, rollRepeats, sanitizeRepeats, type Every, type RepeatsState } from '../calendar/repeats'
import type { AddError, CalendarEvent, CalendarFeed } from '../calendar/events'
import type { Frame } from '../photos/frame'
import { moveId, orderIds } from '../photos/order'
import { addHabit, EMPTY_HABITS, removeHabit, sanitizeHabits, toggleDay, type HabitsState } from '../habits/habits'
import { pushHistory, ramPct, sustained } from '../system/system'
import * as timers_ from '../timer/timer'
import { applyColors, sanitizeThemes, EMPTY_THEMES, type CustomTheme, type ThemesState } from '../theme/custom'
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
  setGameMode,
  selectProfile as selectProfileIn,
  toShellApply,
  addFaz2Modules,
  addFaz3Modules,
  addFaz4Modules,
  addV12Modules, addV13Modules, addLyricsModule, keepOldSizes,
  placeModule as placeModuleIn,
  toggleModule as toggleModuleIn,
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
import { glassLook, renderGlass } from '../theme/glass'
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
    // 'unknown': cekirdek henuz bildirmedi; uyari gosterilmez (inceleme M9).
    access: 'unknown' as EventMap['notifications.access']['status'] | 'unknown',
    shellVisible: true,
    restoredFromBackup: false,
    hotkeyStatus: { hidden: true, nextProfile: true, focusPanel: true, quickNote: true },
    now: clock(),
    // --- Faz 2 ---
    system: null as SystemStats | null,
    history: { cpu: [] as number[], gpu: [] as number[], ram: [] as number[] },
    cpuHigh: false,
    network: null as NetworkStats | null,
    privacy: { microphone: [] as string[], webcam: [] as string[] },
    claude: [] as ClaudeSession[],
    claudeDismissed: [] as string[],
    cards: EMPTY_CARDS as CardsState,
    oldTexts: EMPTY_HISTORY as HistoryState,
    // Az once cope giden kart: birkac saniye "Geri al" gorunur.
    removed: null as { id: string; label: string } | null,
    aiStatus: 'off' as AiStatus,
    timer: timers_.IDLE_TIMER as timers_.TimerState,
    timerNow: clock(),
    themes: EMPTY_THEMES as ThemesState,
    quickNote: false,
    // --- Faz 3 ---
    audio: null as AudioState | null,
    shortcuts: [] as EventMap['shortcuts.list']['items'],
    startApps: null as EventMap['shortcuts.startApps']['items'] | null,
    // --- Faz 4 ---
    icons: {} as Record<string, string>,
    claudeUsage: null as ClaudeUsage | null,
    antigravity: null as AntigravityUsage | null,
    background: null as EventMap['theme.background'] | null,
    openNote: null as string | null,
    habits: EMPTY_HABITS as HabitsState,
    // Tekrarlanan gorevler (takvim); gunu gelince cards'a gorev olarak duser.
    repeats: EMPTY_REPEATS as RepeatsState,
    // Fotograf karti: kimlikler, bellekteki tek gorsel ve konumlanmayi bekleyenler (ilki duzenleniyor).
    calendar: { feeds: [] as CalendarFeed[], adding: false, error: null as AddError | null },
    // Ayarlar takvim baglama bolumunde acilsin.
    settingsCalendars: false,
    // Fotograf duzenleme penceresindeki onizlemeler; pencere kapaninca bosaltilir.
    photoThumbs: {} as Record<string, string>,
    photos: { ids: [] as string[], shown: null as { id: string; url: string } | null, framing: [] as string[] },
    update: { status: 'idle', current: '', next: null } as UpdateState,
    news: null as { title: string; items: News[] } | null,
    // Sarki sozleri: baslik + sanatci anahtariyla, yalnizca bellekte.
    lyrics: {} as Record<string, LyricsData>,
    // Soz karti isigi: seq her vurusta artar (hale yalnizca degisimde atar).
    beat: { source: 'off' as BeatSourceStatus, level: 0, seq: 0, strength: 0 },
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
  const saveCards = () => persist.save('cards', state.cards)
  const saveHistory = () => persist.save('history', state.oldTexts)
  const saveTimer = () => persist.save('timer', state.timer)
  const saveHabits = () => persist.save('habits', state.habits)
  const saveRepeats = () => persist.save('repeats', state.repeats)
  const saveThemes = () => persist.save('themes', state.themes)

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
    sendMonitors()
    applyTheme()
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

  // --- izleyiciler (Faz 2): yalnizca gorunen modullerin verisi istenir ---
  let lastMonitors = ''
  function sendMonitors() {
    if (!state.profiles) return
    const profile = activeProfile(state.profiles)
    const has = (id: ModuleId) => profile.modules.some((m) => m.id === id)
    const thresholds = state.settings.systemThresholds
    const sys = state.system
    const over =
      state.cpuHigh ||
      (sys !== null && ramPct(sys.ramUsedMb, sys.ramTotalMb) >= thresholds.ramPct) ||
      (sys?.gpu?.tempC != null && sys.gpu.tempC >= thresholds.gpuTempC)
    const large = profile.layout === 'full' && profile.modules.some((m) => m.id === 'claude' && m.size === 'l')
    const usage = shownSources(state.settings, state.antigravity?.installed ?? false, large)
    const want = {
      system: has('system'),
      top: has('system') && profile.layout === 'full' && over,
      network: has('network'),
      privacy: true,
      claude: has('notifications'),
      claudeUsage: has('claude') && usage.includes('claude'),
      antigravity: has('claude') && usage.includes('antigravity'),
    }
    // Ses paneli ayri bir izleyici (Faz 3): yalnizca modul gorunurken calisir.
    if (has('audio') !== lastAudio) {
      lastAudio = has('audio')
      bridge.send('audio.subscribe', { on: lastAudio })
    }
    // Sarki sozleri de yalnizca modul gorunurken aranir (lrclib.net'e parca adi gider).
    if (has('lyrics') !== lastLyrics) {
      lastLyrics = has('lyrics')
      bridge.send('lyrics.subscribe', { on: lastLyrics })
    }
    // Vurus yakalama yalnizca soz modulu gorunur ve isik acikken (cekirdek muzik uygulamasinin sesini dinler).
    const beat = has('lyrics') && state.settings.lyricsGlow
    if (beat !== lastBeat) {
      lastBeat = beat
      bridge.send('beat.subscribe', { on: beat })
    }
    const spectrum = has('spectrum') && profile.perfMode !== 'game'
    if (spectrum !== lastSpectrum) {
      lastSpectrum = spectrum
      bridge.send('spectrum.subscribe', { on: spectrum })
    }
    const key = JSON.stringify(want)
    if (key === lastMonitors) return
    lastMonitors = key
    bridge.send('monitor.set', want)
  }
  let lastAudio = false
  let lastLyrics = false
  let lastBeat = false
  // null: cekirdek onceki arayuzun istegini hatirliyor olabilir, ilk durum her zaman bildirilir.
  let lastSpectrum: boolean | null = null

  let cpuHold = sustained(state.settings.systemThresholds.cpuPct, state.settings.systemThresholds.cpuHoldSec * 1000)

  function onSystem(d: SystemStats) {
    state.system = d
    state.cpuHigh = cpuHold(d.cpu, clock())
    // Kucuk grafikler yalnizca normal modda (spec 7); oyun modunda bellek ve stil hesabi yok.
    if (state.perfMode === 'normal') {
      state.history = {
        cpu: pushHistory(state.history.cpu, d.cpu ?? 0),
        gpu: d.gpu ? pushHistory(state.history.gpu, d.gpu.load) : state.history.gpu,
        ram: pushHistory(state.history.ram, ramPct(d.ramUsedMb, d.ramTotalMb)),
      }
    }
    sendMonitors()
  }

  // --- tema (spec 8.4): iskelet fontlari/sekli + (varsa) ozel temanin renkleri ---
  function currentTheme(): CustomTheme | null {
    const profileTheme = state.profiles ? activeProfile(state.profiles).themeId : null
    const id = profileTheme ?? state.settings.themeId
    return id ? (state.themes.items.find((t) => t.id === id) ?? null) : null
  }

  function applyTheme() {
    applySkeleton(root, state.settings.skeleton)
    const theme = currentTheme()
    if (theme) applyColors(root, theme.colors)
    root.dataset.skeleton = state.settings.skeleton
    applyBackground()
  }

  // Ozel arka plan: gorsel ve bulanik kopya CSS degiskenleri olarak (Panel.svelte .backdrop ve cam kartlar).
  // Data URL yalnizca base64 icerir; tirnak kacisi gerekmez.
  function applyBackground() {
    const bg = state.background
    if (bg?.image && bg.blurred && state.settings.backgroundOn) {
      root.style.setProperty('--bg-image', `url("${bg.image}")`)
      root.style.setProperty('--bg-blur', `url("${bg.blurred}")`)
      root.style.setProperty('--bg-dim', String(state.settings.backgroundDim / 100))
      root.classList.toggle('bg-bright', bg.luminance > 0.6)
      root.classList.add('has-bg')
      applyGlass({ image: bg.image, bright: bg.luminance > 0.6 })
    } else {
      applyGlass(null)
      for (const v of ['--bg-image', '--bg-blur', '--bg-dim']) root.style.removeProperty(v)
      root.classList.remove('bg-bright', 'has-bg')
    }
  }

  // Cam saydamligi: ortu ve yazi golgesi hemen, bulanik kopya surgu durunca degisir. Kopya gelene kadar ayni
  // gorselin son kopyasi (yoksa cekirdeginki) gorunur; gec gelen eski istek yok sayilir.
  let glassTimer: ReturnType<typeof setTimeout> | null = null
  let glassWant = ''
  let glassMade: { image: string; clarity: number; url: string } | null = null
  function applyGlass(bg: { image: string; bright: boolean } | null) {
    if (glassTimer) clearTimeout(glassTimer)
    glassTimer = null
    const clarity = state.settings.glassClarity
    if (!bg || state.settings.skeleton !== 'cam' || clarity === 0) {
      glassWant = ''
      glassMade = null
      for (const v of ['--glass-film', '--glass-shade', '--glass-shadow']) root.style.removeProperty(v)
      root.classList.remove('glass-clear')
      return
    }
    const look = glassLook(clarity, bg.bright)
    root.style.setProperty('--glass-film', String(look.film))
    root.style.setProperty('--glass-shade', String(look.shade))
    root.style.setProperty('--glass-shadow', look.shadow)
    root.classList.add('glass-clear')
    const show = (url: string) => {
      glassMade = { image: bg.image, clarity, url }
      root.style.setProperty('--bg-blur', `url("${url}")`)
    }
    if (glassMade?.image === bg.image) root.style.setProperty('--bg-blur', `url("${glassMade.url}")`)
    const want = `${clarity}:${bg.image.length}:${bg.image.slice(-64)}`
    glassWant = want
    if (glassMade?.image === bg.image && glassMade.clarity === clarity) return
    if (clarity === 100) return show(bg.image)
    glassTimer = setTimeout(() => {
      void renderGlass(bg.image, clarity).then((url) => {
        if (url && glassWant === want) show(url)
      })
    }, 150)
  }
  function setBackground(patch: Partial<Pick<Settings, 'backgroundOn' | 'backgroundDim' | 'glassClarity'>>) {
    updateSettings(patch)
    applyBackground()
  }
  const pickBackground = () => bridge.send('theme.pickBackground', {})
  const clearBackground = () => bridge.send('theme.clearBackground', {})

  // --- yerel bildirim (godbless notify): pano kartina cevrilir; diske yazilmaz ---
  let localId = -1
  function onLocalNotify(d: EventMap['local.notify']) {
    state.now = clock()
    const raw: RawNotification = {
      id: localId--,
      aumid: LOCAL_AUMID,
      app: d.app,
      template: 'Local',
      texts: [d.title || d.app, d.text],
      // eslint-disable-next-line svelte/prefer-svelte-reactivity -- gecici hesap, durum degil
      createdAt: new Date(state.now).toISOString(),
    }
    state.board = applyTick(state.board, { added: [raw], removed: [] }, state.now, matcher())
  }

  // --- uygulama logolari (Faz 4): AUMID basina istenir; gelmezse dakikada bir, en fazla 3 kez ---
  const askedIcons: Record<string, { at: number; tries: number }> = {}
  function requestIcons() {
    const now = Date.now()
    for (const c of state.board.cards.values()) {
      if (c.aumid === LOCAL_AUMID || state.icons[c.aumid]) continue
      const a = askedIcons[c.aumid]
      if (a && (a.tries >= 3 || now - a.at < 60_000)) continue
      askedIcons[c.aumid] = { at: now, tries: (a?.tries ?? 0) + 1 }
      bridge.send('app.icon', { aumid: c.aumid })
    }
  }

  // --- zamanlayici: calisirken saniyede bir (spec 7) ---
  let timerInterval: ReturnType<typeof setInterval> | null = null
  function syncTimerTicker() {
    const running = state.timer.status === 'running'
    if (running && !timerInterval) timerInterval = setInterval(timerTick, 1000)
    if (!running && timerInterval) {
      clearInterval(timerInterval)
      timerInterval = null
    }
  }

  function timerTick() {
    state.timerNow = clock()
    const next = timers_.check(state.timer, state.timerNow)
    if (next === state.timer) return
    state.timer = next
    saveTimer()
    syncTimerTicker()
    if (state.settings.timerSound) beep()
  }

  function setTimer(next: timers_.TimerState) {
    state.timer = next
    state.timerNow = clock()
    saveTimer()
    syncTimerTicker()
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

  let prunedOn: DayKey = ''
  // Gun degisimi: bitenler arsive, gunu gelen gorevler ve tekrarlar Bugun'e.
  function rollCalendar(now: number) {
    const today = dayKey(now)
    const { repeats, cards } = rollRepeats(state.repeats, rollDue(archiveOld(state.cards, now), today), today, now)
    setCards(cards)
    if (repeats !== state.repeats) {
      state.repeats = mark(state.repeats, repeats, now)
      saveRepeats()
    }
    if (today !== prunedOn) {
      prunedOn = today
      setHistory(pruneHistory(state.oldTexts, state.cards, now))
    }
  }

  function minuteTick() {
    state.now = clock()
    rollCalendar(state.now)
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
          requestIcons()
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
          requestIcons()
        }),
      ),
      bridge.on('perf.mode', (d) => {
        state.perfMode = d.mode
        root.classList.toggle('game-mode', d.mode === 'game')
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
          else if (d.action === 'quickNote') state.quickNote = true
          else if (state.profiles) setProfiles(nextProfile(state.profiles))
        }),
      ),
      bridge.on('hotkeys.status', (d) => (state.hotkeyStatus = d)),
      bridge.on('tray.action', (d) =>
        whenLoaded(() => {
          if (d.action === 'hidden') toggleHidden()
          else if (d.action === 'gameMode') toggleGameMode()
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
      bridge.on('media.lyrics', (d) => (state.lyrics = rememberLyrics(state.lyrics, d))),
      bridge.on('media.beat', (d) => (state.beat = { ...state.beat, seq: state.beat.seq + 1, strength: d.strength })),
      bridge.on('media.level', (d) => (state.beat = { ...state.beat, level: d.level })),
      bridge.on('media.beatSource', (d) => (state.beat = { ...state.beat, source: d.status, level: d.status === 'listening' ? state.beat.level : 0 })),
      bridge.on('system.stats', onSystem),
      bridge.on('network.stats', (d) => (state.network = d)),
      bridge.on('privacy.inUse', (d) => (state.privacy = d)),
      bridge.on('claude.sessions', (d) => {
        state.claude = d.items
        // Gizlenen oturum yeniden calisip tekrar beklemeye dusunce (since degisir) yine gorunur.
        const live = d.items.map(claudeKey)
        state.claudeDismissed = state.claudeDismissed.filter((k) => live.includes(k))
      }),
      bridge.on('local.notify', (d) => whenLoaded(() => onLocalNotify(d))),
      bridge.on('audio.state', (d) => (state.audio = d)),
      bridge.on('shortcuts.list', (d) => (state.shortcuts = d.items)),
      bridge.on('shortcuts.startApps', (d) => (state.startApps = d.items)),
      bridge.on('claude.usage', (d) => (state.claudeUsage = d)),
      bridge.on('antigravity.usage', (d) => {
        const found = d.installed !== (state.antigravity?.installed ?? false)
        state.antigravity = d
        if (found) whenLoaded(sendMonitors)
      }),
      bridge.on('ai.request', (d) => whenLoaded(() => onAiRequest(d))),
      bridge.on('ai.status', (d) => (state.aiStatus = d.status)),
      bridge.on('theme.background', (d) => {
        state.background = d.image ? d : null
        applyTheme()
      }),
      bridge.on('photos.list', ({ ids }) => {
        const { shown, framing, ids: before } = state.photos
        // Yeni eklenenler sirayla konumlanir (yalnizca kullanicinin az once sectikleri).
        const added = photoPicking ? ids.filter((id) => !before.includes(id)) : []
        photoPicking = false
        state.photos = { ids, shown: shown && ids.includes(shown.id) ? shown : null, framing: [...framing.filter((id) => ids.includes(id)), ...added] }
        if (added.length > 0) updateSettings({ photoId: state.photos.framing[0] })
      }),
      bridge.on('calendar.feeds', ({ items }) => (state.calendar.feeds = items)),
      bridge.on('calendar.events', ({ items }) => (calendarEvents = items)),
      bridge.on('calendar.addResult', ({ error }) => (state.calendar = { ...state.calendar, adding: false, error })),
      bridge.on('photos.data', ({ id, dataUrl }) => {
        if (id === photoWanted) state.photos = { ...state.photos, shown: { id, url: dataUrl } }
      }),
      bridge.on('photos.thumb', ({ id, dataUrl }) => {
        if (thumbsWanted.includes(id)) state.photoThumbs[id] = dataUrl
      }),
      bridge.on('update.state', (d) => {
        state.update = d
        whenLoaded(showNewsOnce)
      }),
      bridge.on('app.icon', (d) => (state.icons = { ...state.icons, [d.aumid]: d.dataUrl })),
    )
  }

  // --- yasam dongusu ---
  async function start() {
    subscribe()
    bridge.send('ui.ready', {})
    const [settings, profiles, rules, snoozes, cards, timer, themes, habits, repeats, history] = await Promise.all([
      persist.load<unknown>('settings'),
      persist.load<ProfilesState>('profiles'),
      persist.load<Rules>('rules'),
      persist.load<Reminders>('snoozes'),
      persist.load<unknown>('cards'),
      persist.load<unknown>('timer'),
      persist.load<unknown>('themes'),
      persist.load<unknown>('habits'),
      persist.load<unknown>('repeats'),
      persist.load<unknown>('history'),
    ])
    await screensReady

    state.settings = withDefaults(settings.value)
    const cleanProfiles = sanitizeProfiles(profiles.value)
    state.profiles = cleanProfiles ?? defaultProfiles(state.screens)
    state.rules = isRules(rules.value) ? rules.value : DEFAULT_RULES
    state.reminders = sanitizeReminders(snoozes.value) ?? EMPTY_REMINDERS
    state.cards = sanitizeCards(cards.value)
    state.oldTexts = sanitizeHistory(history.value)
    state.repeats = sanitizeRepeats(repeats.value)
    rollCalendar(clock())
    state.habits = sanitizeHabits(habits.value)
    state.timer = timers_.sanitizeTimer(timer.value)
    state.themes = sanitizeThemes(themes.value)
    state.restoredFromBackup = [settings, profiles, rules, snoozes, cards, timer, themes, habits, repeats, history].some((r) => r.restoredFromBackup)
    if (!cleanProfiles) saveProfiles()
    // Faz 1'den kalan profillere yeni moduller bir kez eklenir.
    if (state.settings.modulesVersion < 7) {
      if (state.settings.modulesVersion < 2) state.profiles = addFaz2Modules(state.profiles)
      if (state.settings.modulesVersion < 3) state.profiles = addFaz3Modules(state.profiles)
      if (state.settings.modulesVersion < 4) state.profiles = addFaz4Modules(state.profiles)
      if (state.settings.modulesVersion < 5) state.profiles = addLyricsModule(state.profiles)
      if (state.settings.modulesVersion < 6) state.profiles = addV12Modules(state.profiles)
      state.profiles = addV13Modules(keepOldSizes(state.profiles))
      state.settings = { ...state.settings, modulesVersion: 7 }
      saveProfiles()
      saveSettings()
    }
    cpuHold = sustained(state.settings.systemThresholds.cpuPct, state.settings.systemThresholds.cpuHoldSec * 1000)

    applyProfile()
    bridge.send('hotkeys.set', { ...state.settings.hotkeys })
    if (state.settings.firstRunDone) bridge.send('autostart.set', { enabled: state.settings.autostart })
    bridge.send('tray.setHidden', { on: state.hidden })
    bridge.send('update.setAuto', { on: state.settings.autoUpdate })
    if (state.settings.aiRead) bridge.send('ai.listen', { on: true })

    loaded = true
    for (const fn of queue.splice(0)) fn()
    state.now = clock()
    evaluateReminders()
    scheduleMinute()
    timerTick()
    syncTimerTicker()
    state.ready = true
  }

  function destroy() {
    for (const off of offs.splice(0)) off()
    for (const t of timers.splice(0)) {
      clearTimeout(t)
      clearInterval(t)
    }
    if (reminderTimer) clearTimeout(reminderTimer)
    if (timerInterval) clearInterval(timerInterval)
    if (glassTimer) clearTimeout(glassTimer)
    if (removedTimer) clearTimeout(removedTimer)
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
    if (aumid && aumid !== LOCAL_AUMID) bridge.send('app.focus', { aumid })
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

  // Bildirimi goreve cevirir (spec 2). Mesaj metni diske yazilmaz: gorev yalnizca sohbet adini tasir.
  function cardToTask(key: string) {
    const card = state.board.cards.get(key)
    if (!card) return
    const label = card.conversation === card.app ? card.app : `${card.conversation} (${card.app})`
    setCards(addCard(state.cards, `Cevap ver: ${label}`, 'today', clock()))
  }

  // --- kartlar ---
  function setCards(next: CardsState) {
    if (next === state.cards) return
    state.cards = stampChanged(state.cards, next, clock())
    saveCards()
  }
  function setHistory(next: HistoryState) {
    if (next === state.oldTexts) return
    state.oldTexts = next
    saveHistory()
  }
  const findCard = (id: string) => state.cards.items.find((c) => c.id === id)
  const keepOld = (c: TaskCard) => setHistory(remember(state.oldTexts, c, clock()))

  // Kullanicinin pes pese yazmasi tek hal sayilir; ara 5 dakikayi asinca yeni hal baslar.
  const SESSION = 5 * 60_000
  // Son tustan bu kadar sonrasina dek "kullanici yaziyor" sayilir; Claude o nota dokunamaz.
  const TYPING = 60_000
  let lastEdit: { id: string; at: number } | null = null
  function editText(id: string, patch: { title?: string; text?: string }, apply: (s: CardsState) => CardsState) {
    const c = findCard(id)
    if (!c || ((patch.title ?? c.title) === c.title && (patch.text ?? c.text) === c.text)) return apply(state.cards)
    const now = clock()
    if (lastEdit?.id !== id || now - lastEdit.at > SESSION) keepOld(c)
    lastEdit = { id, at: now }
    return setFlags(apply(state.cards), id, { by: undefined })
  }

  // Silinen kart cop kutusuna gider; birkac saniye "Geri al" gorunur.
  let removedTimer: ReturnType<typeof setTimeout> | null = null
  function trash(id: string) {
    const c = findCard(id)
    if (!c) return
    setCards(trashCard(state.cards, id, clock()))
    state.removed = { id, label: c.column === null ? noteTitle(c) : c.text }
    if (removedTimer) clearTimeout(removedTimer)
    removedTimer = setTimeout(() => (state.removed = null), 8000)
  }
  const trashApi = {
    items: () => trashed(state.cards),
    restore: (id: string) => {
      setCards(restoreCard(state.cards, id))
      if (state.removed?.id === id) state.removed = null
    },
    purge: (id: string) => setCards(deleteCard(state.cards, id)),
    empty: () => setCards({ ...state.cards, items: state.cards.items.filter((c) => c.deletedAt === undefined) }),
  }

  // Eski bir hale doner; simdiki hal de saklanir.
  function restoreVersion(id: string, v: Version) {
    const c = findCard(id)
    if (!c) return
    keepOld(c)
    lastEdit = null
    const s = c.column === null ? updateNote(state.cards, id, { title: v.title, text: v.text }) : updateCard(state.cards, id, { text: v.text })
    setCards(setFlags(s, id, { by: v.by, aiAt: undefined }))
  }
  const historyApi = {
    of: (id: string) => versionsOf(state.oldTexts, id),
    restore: restoreVersion,
    canUndoAi: (id: string) => lastOwn(state.oldTexts, id) !== null,
    undoAi: (id: string) => {
      const v = lastOwn(state.oldTexts, id)
      if (v) restoreVersion(id, v)
    },
  }

  // --- Claude baglantisi: istek cekirdekten gelir, kurallari lib/ai/tools uygular ---
  const AI_PER_MINUTE = 60
  let aiChanges: number[] = []
  function onAiRequest(d: EventMap['ai.request']) {
    const now = clock()
    let args: unknown = null
    try {
      args = JSON.parse(d.args)
    } catch {
      // runTool reddeder
    }
    const { aiRead, aiWrite, aiDelete } = state.settings
    let r: AiResult = runTool(
      {
        cards: state.cards,
        allow: { read: aiRead, write: aiWrite, remove: aiDelete },
        today: dayKey(now),
        now,
        typing: (id) => state.openNote === id && lastEdit?.id === id && now - lastEdit.at < TYPING,
      },
      d.tool,
      args,
    )
    if (r.cards) {
      aiChanges = aiChanges.filter((t) => now - t < 60_000)
      if (aiChanges.length >= AI_PER_MINUTE) r = { ok: false, text: 'Dakikada en fazla 60 değişiklik yapılabilir. Biraz bekle.' }
      else {
        aiChanges.push(now)
        if (r.keep) {
          keepOld(r.keep)
          lastEdit = null
        }
        setCards(r.cards!)
      }
    }
    bridge.send('ai.reply', { id: d.id, ok: r.ok, text: r.text })
  }
  // Gorme izni kapaninca digerleri de kapanir ve Claude Code kaydi silinir.
  function setAi(patch: Partial<Pick<Settings, 'aiRead' | 'aiWrite' | 'aiDelete'>>) {
    const before = state.settings.aiRead
    updateSettings(patch.aiRead === false ? { aiRead: false, aiWrite: false, aiDelete: false } : patch)
    if (state.settings.aiRead === before) return
    bridge.send('ai.listen', { on: state.settings.aiRead })
    bridge.send('ai.register', { on: state.settings.aiRead })
  }

  // --- yenilikler ---
  // Guncellemeden sonraki ilk acilista bir kez; atlanan surumlerin hepsi. Ilk kurulumda gosterilmez.
  function showNewsOnce() {
    const { current } = state.update
    const { seenVersion, firstRunDone } = state.settings
    if (!current || current === seenVersion) return
    const items = firstRunDone ? newsBetween(seenVersion || BEFORE_NEWS, current) : []
    if (items.length > 0) state.news = { title: 'Yenilikler', items }
    else updateSettings({ seenVersion: current })
  }
  const newsApi = {
    all: () => (state.news = { title: 'Yenilikler', items: NEWS }),
    next: () => (state.news = { title: 'Neler geliyor?', items: parseNews(state.update.notes ?? '') }),
    close: () => {
      state.news = null
      if (state.update.current && state.update.current !== state.settings.seenVersion) updateSettings({ seenVersion: state.update.current })
    },
  }

  const cardsApi = {
    add: (text: string, column: Column | null, color?: CardColor) => setCards(addCard(state.cards, text, column, clock(), color)),
    update: (id: string, patch: { text?: string; color?: CardColor }) => setCards(editText(id, patch, (s) => updateCard(s, id, patch))),
    // Claude'a verilen isler onun gorev listesinde gorunur.
    assign: (id: string, on: boolean) => setCards(setFlags(state.cards, id, { owner: on ? 'claude' : undefined })),
    move: (id: string, column: Column | null) => setCards(moveCard(state.cards, id, column, clock())),
    remove: trash,
    addDated: (text: string, due: DayKey) => setCards(addDated(state.cards, text, due, dayKey(clock()), clock())),
    setDue: (id: string, due: DayKey | null) => setCards(setDue(state.cards, id, due, dayKey(clock()))),
  }

  // --- tekrarlanan gorevler ---
  const repeatsApi = {
    add: (text: string, every: Every, start: DayKey) => {
      const now = clock()
      state.repeats = mark(state.repeats, addRepeat(state.repeats, text, every, start, dayKey(now), now), now)
      saveRepeats()
      rollCalendar(now) // bugune eklenen hemen gorev olur
    },
    remove: (id: string) => {
      state.repeats = mark(state.repeats, removeRepeat(state.repeats, id), clock())
      saveRepeats()
    },
  }

  // --- fotograf ---
  let photoWanted = ''
  let photoPicking = false
  let thumbsWanted: string[] = [] // bilerek tepkisiz: loadThumbs bir $effect icinden cagrilir
  const photosApi = {
    pick: () => {
      photoPicking = true
      bridge.send('photos.pick', {})
    },
    remove: (id: string) => {
      const photoFrames = { ...state.settings.photoFrames }
      delete photoFrames[id]
      const ids = orderIds(state.photos.ids, state.settings.photoOrder)
      const at = ids.indexOf(id)
      const rest = ids.filter((x) => x !== id)
      const current = state.settings.photoId
      // Gorunen fotograf kaldirilinca basa degil, sonrakine gecer.
      const photoId = rest.includes(current) || rest.length === 0 ? current : rest[Math.max(0, at) % rest.length]
      updateSettings({ photoFrames, photoId, photoOrder: state.settings.photoOrder.filter((x) => x !== id) })
      bridge.send('photos.remove', { id })
    },
    // to: yeni yeri (0: en bas).
    move: (id: string, to: number) => updateSettings({ photoOrder: moveId(orderIds(state.photos.ids, state.settings.photoOrder), id, to) }),
    show: (id: string) => updateSettings({ photoId: id }),
    loadThumbs: (ids: string[]) => {
      for (const id of ids) {
        if (thumbsWanted.includes(id)) continue
        thumbsWanted.push(id)
        bridge.send('photos.thumb', { id })
      }
    },
    dropThumbs: () => {
      thumbsWanted = []
      state.photoThumbs = {}
    },
    frame: (id: string) => {
      updateSettings({ photoId: id })
      state.photos.framing = [id]
    },
    // Toplu eklemede kalanlari ortali birakir.
    skipFraming: () => (state.photos.framing = []),
    // null: oldugu gibi birak. Sirada baska yeni fotograf varsa ona gecer.
    framed: (id: string, frame: Frame | null) => {
      const framing = state.photos.framing.filter((x) => x !== id)
      state.photos.framing = framing
      updateSettings({
        ...(frame ? { photoFrames: { ...state.settings.photoFrames, [id]: frame } } : {}),
        ...(framing.length > 0 ? { photoId: framing[0] } : {}),
      })
    },
    load: (id: string) => {
      photoWanted = id
      if (state.photos.shown?.id !== id) bridge.send('photos.get', { id })
    },
  }

  // --- bagli takvimler ---
  // Yuzlerce etkinlik olabilir; derin izleme gerekmez.
  let calendarEvents = $state.raw<CalendarEvent[]>([])
  const calendarApi = {
    events: () => calendarEvents,
    add: (url: string) => {
      state.calendar = { ...state.calendar, adding: true, error: null }
      bridge.send('calendar.add', { url })
    },
    remove: (id: string) => bridge.send('calendar.remove', { id }),
    color: (id: string) => bridge.send('calendar.color', { id }),
    refresh: () => bridge.send('calendar.refresh', {}),
    openSite: (source: 'google' | 'apple') => bridge.send('calendar.openSite', { source }),
    setup: () => {
      state.settingsCalendars = true
      state.view = 'settings'
    },
  }

  // --- gunluk takip ---
  function setHabits(next: HabitsState) {
    if (next === state.habits) return
    state.habits = mark(state.habits, next, clock())
    saveHabits()
  }
  const habitsApi = {
    add: (name: string) => setHabits(addHabit(state.habits, name, clock())),
    remove: (id: string) => setHabits(removeHabit(state.habits, id)),
    toggle: (id: string, day: DayKey) => setHabits(toggleDay(state.habits, id, day, dayKey(clock()))),
  }

  // --- zamanlayici eylemleri ---
  const timerApi = {
    start: (minutes: number) => setTimer(timers_.start(minutes * 60_000, clock())),
    pomodoro: () => setTimer(timers_.startPomodoro(clock())),
    pause: () => setTimer(timers_.pause(state.timer, clock())),
    resume: () => setTimer(timers_.resume(state.timer, clock())),
    reset: () => setTimer(timers_.reset()),
    next: () => setTimer(timers_.nextPhase(state.timer, clock())),
  }

  // --- temalar ---
  function setThemes(next: ThemesState) {
    state.themes = next
    saveThemes()
    applyTheme()
  }
  function setTheme(id: string | null) {
    updateSettings({ themeId: id })
    applyTheme()
  }
  function setSystemThresholds(t: Settings['systemThresholds']) {
    updateSettings({ systemThresholds: t })
    cpuHold = sustained(t.cpuPct, t.cpuHoldSec * 1000)
    sendMonitors()
  }
  function toggleModule(id: ModuleId) {
    if (!state.profiles) return
    const profile = activeProfile(state.profiles)
    updateProfile(profile.id, toggleModuleIn(profile, id))
  }
  const dismissClaude = (s: ClaudeSession) => (state.claudeDismissed = [...state.claudeDismissed, claudeKey(s)])
  const claudeItems = () => state.claude.filter((s) => !state.claudeDismissed.includes(claudeKey(s)))

  // --- ses ve kisayollar (Faz 3) ---
  const audioApi = {
    setDefault: (deviceId: string) => bridge.send('audio.setDefault', { deviceId }),
    setVolume: (target: AudioTarget, volume: number, appId: string | null = null) =>
      bridge.send('audio.setVolume', { target, appId, volume: Math.min(1, Math.max(0, volume)) }),
    setMute: (target: AudioTarget, muted: boolean, appId: string | null = null) => bridge.send('audio.setMute', { target, appId, muted }),
  }
  const shortcutsApi = {
    run: (id: string) => bridge.send('shortcuts.run', { id }),
    remove: (id: string) => bridge.send('shortcuts.remove', { id }),
    pick: (kind: 'app' | 'folder' | 'script') => bridge.send('shortcuts.pick', { kind }),
    addSite: (name: string, url: string) => bridge.send('shortcuts.addSite', { name, url }),
    addAction: (action: ShortcutAction) =>
      bridge.send('shortcuts.addAction', { action }),
    rename: (id: string, name: string) => bridge.send('shortcuts.rename', { id, name }),
    move: (id: string, index: number) => bridge.send('shortcuts.move', { id, index }),
    addGroup: (name: string, ids: string[]) => bridge.send('shortcuts.addGroup', { name, ids }),
    loadStartApps: () => bridge.send('shortcuts.startApps', {}),
    addStartApp: (token: string) => bridge.send('shortcuts.addStartApp', { token }),
    pickIcon: (id: string) => bridge.send('shortcuts.pickIcon', { id }),
    clearIcon: (id: string) => bridge.send('shortcuts.clearIcon', { id }),
  }

  // --- Faz 4 eylemleri ---
  const notesApi = {
    // Yeni not acilir ve not defteri gorunumunde duzenlenir.
    create: () => {
      const before = state.cards
      setCards(addNote(state.cards, '', '', clock(), 'plain', true))
      if (state.cards !== before) state.openNote = state.cards.items.at(-1)!.id
    },
    add: (title: string, body: string) => setCards(addNote(state.cards, title, body, clock())),
    update: (id: string, patch: { title?: string; text?: string; color?: CardColor }) => setCards(editText(id, patch, (s) => updateNote(s, id, patch))),
    hide: (id: string, on: boolean) => setCards(setFlags(state.cards, id, { hiddenFromAi: on || undefined })),
    pin: (id: string, on: boolean) => setCards(pinNote(state.cards, id, on ? clock() : null)),
    open: (id: string) => (state.openNote = id),
    // Ici silinip kapatilan not son dolu haliyle cope gider; hic yazilmamis not iz birakmaz.
    close: () => {
      const id = state.openNote
      state.openNote = null
      lastEdit = null
      let c = id ? findCard(id) : undefined
      if (!id || !c || c.deletedAt !== undefined) return
      const text = dropEmptyItems(c.text)
      if (text !== c.text) {
        setCards(updateNote(state.cards, id, { text }))
        c = findCard(id)!
      }
      const old = historyApi.of(id)[0]
      if (isBlank(c) && old) {
        setCards(updateNote(state.cards, id, { title: old.title, text: old.text }))
        trash(id)
      } else if (isBlank(c)) setCards(dropEmptyNote(state.cards, id))
      else if (c.aiAt !== undefined) setCards(setFlags(state.cards, id, { aiAt: undefined }))
    },
  }

  // Calisma (normal mod) profilinde serit <-> tam ekran (Faz 4).
  function toggleLayout() {
    if (!state.profiles) return
    const p = activeProfile(state.profiles)
    updateProfile(p.id, { layout: p.layout === 'full' ? 'strip' : 'full' })
  }

  function placeModule(id: ModuleId, col: number, beforeId: ModuleId | null) {
    if (!state.profiles) return
    const p = activeProfile(state.profiles)
    updateProfile(p.id, placeModuleIn(p, id, col, beforeId))
  }

  const openTaskManager = () => bridge.send('system.openTaskManager', {})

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
    if ('lyricsGlow' in patch || 'usageSource' in patch || 'usageBoth' in patch) sendMonitors()
  }

  function updateProfiles(next: ProfilesState) {
    state.profiles = next
    saveProfiles()
    applyProfile()
  }

  // --- ayarlar (Gorev 17) ---
  function setSkeleton(id: SkeletonId) {
    updateSettings({ skeleton: id })
    applyTheme()
  }

  // Oyun modu elle acilip kapanir (otomatik algilama kaldirildi).
  const gameModeOn = () => !!state.profiles && state.profiles.activeId === state.profiles.gameProfileId
  function toggleGameMode() {
    if (!state.profiles) return
    setProfiles(setGameMode(state.profiles, !gameModeOn()))
  }

  function setHotkeys(hotkeys: Settings['hotkeys']) {
    updateSettings({ hotkeys })
    bridge.send('hotkeys.set', { ...hotkeys })
  }

  function setAutostart(enabled: boolean) {
    updateSettings({ autostart: enabled })
    bridge.send('autostart.set', { enabled })
  }

  const checkUpdate = () => bridge.send('update.check', {})
  const applyUpdate = () => bridge.send('update.apply', {})
  function setAutoUpdate(on: boolean) {
    updateSettings({ autoUpdate: on })
    bridge.send('update.setAuto', { on })
  }

  // Windows ile baslama kayit defterine ancak kullanici ilk acilisi bitirince yazilir.
  function finishFirstRun(keywords: string[], autostart: boolean) {
    updateSettings({ keywords, autostart, firstRunDone: true })
    bridge.send('autostart.set', { enabled: autostart })
  }

  const keyboard = (want: boolean) => bridge.send('shell.keyboard', { want })
  const openWeatherDay = (lat: number, lon: number, day: number) => bridge.send('weather.openDay', { lat, lon, day })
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
    setBackground,
    pickBackground,
    clearBackground,
    toggleGameMode,
    gameModeOn,
    setHotkeys,
    setAutostart,
    checkUpdate,
    applyUpdate,
    setAutoUpdate,
    finishFirstRun,
    keyboard,
    identify,
    openWeatherDay,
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
    cardToTask,
    cards: cardsApi,
    habits: habitsApi,
    repeats: repeatsApi,
    photos: photosApi,
    calendar: calendarApi,
    timer: timerApi,
    setThemes,
    setTheme,
    applyTheme,
    setSystemThresholds,
    toggleModule,
    dismissClaude,
    claudeItems,
    audio: audioApi,
    shortcuts: shortcutsApi,
    notes: notesApi,
    trash: trashApi,
    history: historyApi,
    news: newsApi,
    setAi,
    toggleLayout,
    placeModule,
    openTaskManager,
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


// Yerel (godbless notify) kartlarinin sahte AUMID'i: tiklaninca acilacak uygulama yok.
export const LOCAL_AUMID = 'godbless.local'

const claudeKey = (s: ClaudeSession) => `${s.id}:${s.since}`

// Zamanlayici bitis sesi: kisa, yumusak iki ton (dosya yok, CSP'ye takilmaz).
function beep() {
  try {
    const ctx = new AudioContext()
    const tone = (freq: number, at: number) => {
      const osc = ctx.createOscillator()
      const gain = ctx.createGain()
      osc.frequency.value = freq
      gain.gain.setValueAtTime(0.0001, ctx.currentTime + at)
      gain.gain.exponentialRampToValueAtTime(0.15, ctx.currentTime + at + 0.02)
      gain.gain.exponentialRampToValueAtTime(0.0001, ctx.currentTime + at + 0.35)
      osc.connect(gain).connect(ctx.destination)
      osc.start(ctx.currentTime + at)
      osc.stop(ctx.currentTime + at + 0.4)
    }
    tone(880, 0)
    tone(660, 0.4)
    setTimeout(() => void ctx.close(), 1500)
  } catch {
    // ses yoksa sessiz gecer
  }
}
