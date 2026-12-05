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

export type StoreKey = 'settings' | 'profiles' | 'rules' | 'snoozes' | 'cards' | 'timer' | 'themes'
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

export type ClaudeSession = { id: string; project: string; status: 'idle' | 'waiting'; since: number }

export type EventMap = {
  'notifications.access': { status: 'allowed' | 'denied' | 'unspecified' }
  'notifications.snapshot': { items: RawNotification[] }
  'notifications.tick': { added: RawNotification[]; removed: number[] }
  'media.state': MediaState
  'media.removed': { sessionId: string }
  'media.art': { sessionId: string; dataUrl: string }
  'game.state': { active: boolean; process: string | null }
  'perf.mode': { mode: PerfModeName }
  'auto.paused': { paused: boolean }
  'display.changed': { screens: Screen[] }
  'shell.status': { visible: boolean; reason: 'screen-missing' | null }
  'shell.dropped': { screenId: string; edge: Edge }
  'hotkey.pressed': { action: 'hidden' | 'nextProfile' | 'quickNote' }
  'hotkeys.status': { hidden: boolean; nextProfile: boolean; focusPanel: boolean; quickNote: boolean }
  'tray.action': { action: 'profile' | 'hidden' | 'settings'; id: string | null }
  'store.data': { key: StoreKey; json: string | null; restoredFromBackup: boolean }
  'power.resumed': Record<string, never>
  'app.exiting': Record<string, never>
  'system.stats': SystemStats
  'network.stats': NetworkStats
  'privacy.inUse': { microphone: string[]; webcam: string[] }
  'claude.sessions': { items: ClaudeSession[] }
  'local.notify': { title: string; text: string; app: string }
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
  'game.setExceptions': { processes: string[] }
  'autostart.set': { enabled: boolean }
  'tray.setProfiles': { items: { id: string; name: string }[]; activeId: string }
  'tray.setHidden': { on: boolean }
  'system.openNotificationSettings': Record<string, never>
  'monitor.set': { system: boolean; top: boolean; network: boolean; privacy: boolean; claude: boolean }
}

export type EventType = keyof EventMap
export type CommandType = keyof CommandMap
