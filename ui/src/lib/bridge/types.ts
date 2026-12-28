import type { AddError, CalendarEvent, CalendarFeed } from '../calendar/events'
import type { LyricsData } from '../media/lyrics'

export type BeatSourceStatus = 'listening' | 'unavailable' | 'off'
// Kopru sozlesmesi: C# tarafi src/Godbless.Core/Bridge/ (plan Gorev 2). Alan adlari birebir ayni olmali.

export type Rect = { x: number; y: number; width: number; height: number }

export type Screen = {
  id: string
  index: number
  name: string
  bounds: Rect
  workArea: Rect
  primary: boolean
  scale: number
}

export type RawNotification = {
  id: number
  aumid: string
  app: string
  template: string
  texts: string[]
  createdAt: string // ISO 8601
}

export type MediaStatus = 'playing' | 'paused' | 'stopped'

export type MediaState = {
  sessionId: string
  app: string
  title: string
  artist: string
  status: MediaStatus
  positionMs: number | null
  durationMs: number | null
  isCurrent: boolean
}

export type StoreKey = 'settings' | 'profiles' | 'rules' | 'snoozes' | 'cards' | 'timer' | 'themes' | 'habits' | 'repeats' | 'history'
export type PerfModeName = 'game' | 'normal'
export type Edge = 'left' | 'right'
export type Layout = 'strip' | 'full'

export type GpuStats = { load: number; tempC: number | null; vramUsedMb: number; vramTotalMb: number }

export type SystemStats = {
  cpu: number | null
  ramUsedMb: number
  ramTotalMb: number
  gpu: GpuStats | null
  uptimeSec: number
  top: { name: string; cpu: number }[] | null
}

export type NetworkStats = {
  gatewayMs: number | null
  internetMs: number | null
  internetAvgMs: number | null
  internetLoss: number
  downBps: number | null
  upBps: number | null
}

export type AudioEndpoint = { id: string; name: string; volume: number; muted: boolean }
export type AudioState = {
  outputs: { id: string; name: string; isDefault: boolean }[]
  output: AudioEndpoint | null
  input: AudioEndpoint | null
  apps: AudioEndpoint[]
}
export type ShortcutKind = 'app' | 'folder' | 'script' | 'site' | 'action' | 'startApp' | 'group'
export type StartAppItem = { token: string; name: string }
export type ShortcutAction = 'lock' | 'screenOff' | 'muteMic' | 'muteOutput'
// icon: ozel simge (data URL); Baslat menusu logosu ayri gelir: app.icon "shortcut:<id>".
export type ShortcutView = { id: string; name: string; kind: ShortcutKind; detail: string; icon?: string | null }
export type AudioTarget = 'output' | 'input' | 'app'

export type UsageWindow = { usedPercentage: number; resetsAt: number | null }
// error: 'login' (Claude Code girisi yenilenmeli), 'network' ya da null
export type ClaudeUsage = {
  fiveHour: UsageWindow | null
  sevenDay: UsageWindow | null
  receivedAt: number
  error?: 'login' | 'network' | null
}

// error: 'closed' (Antigravity kapali; son deger durur), 'format' (cevap taninmadi) ya da null
export type AntigravityUsage = {
  installed: boolean
  groups: { name: string; fiveHour: UsageWindow | null; sevenDay: UsageWindow | null }[]
  receivedAt: number
  error: 'closed' | 'format' | null
}

// Claude baglantisi: 'off' | 'busy' (kaydediliyor) | 'on' | 'noCli' (claude.exe yok) | 'failed'
export type AiStatus = 'off' | 'busy' | 'on' | 'noCli' | 'failed'

// next ve notes (paketin icindeki yenilikler) yalnizca 'ready' iken dolu. 'unsupported': kurulumla yuklenmemis kopya.
export type UpdateState = {
  status: 'idle' | 'current' | 'checking' | 'downloading' | 'ready' | 'failed' | 'unsupported'
  current: string
  next: string | null
  notes?: string | null
}

export type ClaudeSession = { id: string; project: string; status: 'idle' | 'waiting'; since: number }

export type EventMap = {
  'notifications.access': { status: 'allowed' | 'denied' | 'unspecified' }
  'notifications.snapshot': { items: RawNotification[] }
  'notifications.tick': { added: RawNotification[]; removed: number[] }
  'media.state': MediaState
  'media.removed': { sessionId: string }
  'media.art': { sessionId: string; dataUrl: string }
  'media.lyrics': LyricsData
  // Soz karti isigi: muzik uygulamasinin sesinden vurus gucu (0-1), saniyede 4 kez seviye (0-1) ve kaynak durumu.
  'media.beat': { strength: number }
  'media.level': { level: number }
  'media.beatSource': { status: BeatSourceStatus }
  'perf.mode': { mode: PerfModeName }
  'display.changed': { screens: Screen[] }
  'shell.status': { visible: boolean; reason: 'screen-missing' | null }
  'shell.dropped': { screenId: string; edge: Edge }
  'hotkey.pressed': { action: 'hidden' | 'nextProfile' | 'quickNote' }
  'hotkeys.status': { hidden: boolean; nextProfile: boolean; focusPanel: boolean; quickNote: boolean }
  'tray.action': { action: 'profile' | 'hidden' | 'settings' | 'gameMode'; id: string | null }
  'store.data': { key: StoreKey; json: string | null; restoredFromBackup: boolean }
  'power.resumed': Record<string, never>
  'app.exiting': Record<string, never>
  'system.stats': SystemStats
  'network.stats': NetworkStats
  'privacy.inUse': { microphone: string[]; webcam: string[] }
  'claude.sessions': { items: ClaudeSession[] }
  'local.notify': { title: string; text: string; app: string }
  'audio.state': AudioState
  'shortcuts.list': { items: ShortcutView[] }
  'shortcuts.startApps': { items: StartAppItem[] }
  // Ozel arka plan (CarPlay/Cam temalari): data URL'ler; yoksa null.
  'theme.background': { image: string | null; blurred: string | null; luminance: number }
  'claude.usage': ClaudeUsage
  'antigravity.usage': AntigravityUsage
  // Claude'un arac cagrisi; args JSON metnidir. Cevap: ai.reply.
  'ai.request': { id: number; tool: string; args: string }
  'ai.status': { status: AiStatus }
  'app.icon': { aumid: string; dataUrl: string }
  'update.state': UpdateState
  'media.spectrum': { bars: number[] }
  'photos.list': { ids: string[] }
  'photos.data': { id: string; dataUrl: string }
  'photos.thumb': { id: string; dataUrl: string }
  'calendar.feeds': { items: CalendarFeed[] }
  'calendar.events': { items: CalendarEvent[] }
  'calendar.addResult': { error: AddError | null }
}

export type CommandMap = {
  'ui.ready': Record<string, never>
  'app.exitReady': Record<string, never>
  'app.focus': { aumid: string }
  'media.command': { action: 'playPause' | 'next' | 'previous'; sessionId: string }
  'shell.apply': { screenId: string; layout: Layout; edge: Edge; width: number }
  'shell.keyboard': { want: boolean }
  'shell.identify': Record<string, never>
  'shell.dragStart': Record<string, never>
  'perf.setMode': { mode: PerfModeName }
  'store.load': { key: StoreKey }
  'store.save': { key: StoreKey; json: string }
  'hotkeys.set': { hidden: string; nextProfile: string; focusPanel: string; quickNote: string }
  'autostart.set': { enabled: boolean }
  'tray.setProfiles': { items: { id: string; name: string }[]; activeId: string }
  'tray.setHidden': { on: boolean }
  'system.openNotificationSettings': Record<string, never>
  'monitor.set': { system: boolean; top: boolean; network: boolean; privacy: boolean; claude: boolean; claudeUsage: boolean; antigravity: boolean }
  'audio.subscribe': { on: boolean }
  'lyrics.subscribe': { on: boolean }
  'beat.subscribe': { on: boolean }
  'audio.setDefault': { deviceId: string }
  'audio.setVolume': { target: AudioTarget; appId: string | null; volume: number }
  'audio.setMute': { target: AudioTarget; appId: string | null; muted: boolean }
  'shortcuts.run': { id: string }
  'shortcuts.remove': { id: string }
  'shortcuts.pick': { kind: 'app' | 'folder' | 'script' }
  'shortcuts.addSite': { name: string; url: string }
  'shortcuts.addAction': { action: ShortcutAction }
  'shortcuts.rename': { id: string; name: string }
  'shortcuts.move': { id: string; index: number }
  'shortcuts.addGroup': { name: string; ids: string[] }
  'shortcuts.startApps': Record<string, never>
  'shortcuts.addStartApp': { token: string }
  'shortcuts.pickIcon': { id: string }
  'shortcuts.clearIcon': { id: string }
  'app.icon': { aumid: string }
  'system.openTaskManager': Record<string, never>
  'theme.pickBackground': Record<string, never>
  'theme.clearBackground': Record<string, never>
  'spectrum.subscribe': { on: boolean }
  'photos.pick': Record<string, never>
  'photos.get': { id: string }
  'photos.thumb': { id: string }
  'photos.remove': { id: string }
  'calendar.add': { url: string }
  'calendar.remove': { id: string }
  'calendar.color': { id: string }
  'calendar.refresh': Record<string, never>
  'calendar.openSite': { source: 'google' | 'apple' }
  'weather.openDay': { lat: number; lon: number; day: number }
  'ai.listen': { on: boolean }
  'ai.register': { on: boolean }
  'ai.reply': { id: number; ok: boolean; text: string }
  'update.check': Record<string, never>
  'update.apply': Record<string, never>
  'update.setAuto': { on: boolean }
}

export type EventType = keyof EventMap
export type CommandType = keyof CommandMap
