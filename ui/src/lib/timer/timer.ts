// Zamanlayici / pomodoro (spec 7): hazir sureler ve 25/5 pomodoro. Saf durum; bitis "endsAt" ile tutulur ki
// panel yeniden yuklense de dogru kalsin. Bitince kart vurgulanir; Windows bildirimi yok.

export type TimerState = {
  version: 1
  status: 'idle' | 'running' | 'paused' | 'done'
  label: string
  durationMs: number
  endsAt: number | null // running
  remainingMs: number // paused
  pomodoro: { phase: 'work' | 'break'; round: number } | null
  finishedAt: number | null
}

export const IDLE_TIMER: TimerState = {
  version: 1,
  status: 'idle',
  label: '',
  durationMs: 0,
  endsAt: null,
  remainingMs: 0,
  pomodoro: null,
  finishedAt: null,
}

export const PRESETS_MIN = [5, 10, 15, 30, 60]
export const POMODORO = { workMin: 25, breakMin: 5 }
const MIN = 60_000

export function start(durationMs: number, now: number, label = ''): TimerState {
  return { ...IDLE_TIMER, status: 'running', label, durationMs, endsAt: now + durationMs, remainingMs: durationMs }
}

export function startPomodoro(now: number, phase: 'work' | 'break' = 'work', round = 1): TimerState {
  const ms = (phase === 'work' ? POMODORO.workMin : POMODORO.breakMin) * MIN
  return { ...start(ms, now, phase === 'work' ? 'Odak' : 'Mola'), pomodoro: { phase, round } }
}

export function remaining(t: TimerState, now: number): number {
  if (t.status === 'running' && t.endsAt !== null) return Math.max(0, t.endsAt - now)
  if (t.status === 'paused') return t.remainingMs
  return 0
}

export function pause(t: TimerState, now: number): TimerState {
  if (t.status !== 'running') return t
  return { ...t, status: 'paused', remainingMs: remaining(t, now), endsAt: null }
}

export function resume(t: TimerState, now: number): TimerState {
  if (t.status !== 'paused') return t
  return { ...t, status: 'running', endsAt: now + t.remainingMs }
}

export const reset = (): TimerState => IDLE_TIMER

// Suresi dolduysa "done"a gecer; degisiklik yoksa ayni nesne doner.
export function check(t: TimerState, now: number): TimerState {
  if (t.status !== 'running' || t.endsAt === null || now < t.endsAt) return t
  return { ...t, status: 'done', endsAt: null, remainingMs: 0, finishedAt: t.endsAt }
}

// Pomodoro'da bitenden sonra siradaki evre (odak → mola → odak, tur artar).
export function nextPhase(t: TimerState, now: number): TimerState {
  if (!t.pomodoro) return reset()
  const { phase, round } = t.pomodoro
  return phase === 'work' ? startPomodoro(now, 'break', round) : startPomodoro(now, 'work', round + 1)
}

export function format(ms: number): string {
  const total = Math.ceil(ms / 1000)
  const h = Math.floor(total / 3600)
  const m = Math.floor((total % 3600) / 60)
  const s = total % 60
  const mm = String(m).padStart(2, '0')
  const ss = String(s).padStart(2, '0')
  return h > 0 ? `${h}:${mm}:${ss}` : `${mm}:${ss}`
}

export function sanitizeTimer(value: unknown): TimerState {
  const v = value as Partial<TimerState> | null
  if (!v || typeof v !== 'object') return IDLE_TIMER
  const n = (x: unknown) => (typeof x === 'number' && Number.isFinite(x) && x >= 0 ? x : null)
  const status = v.status
  if (status !== 'running' && status !== 'paused' && status !== 'done') return IDLE_TIMER
  const duration = n(v.durationMs)
  if (duration === null || duration <= 0 || duration > 24 * 3_600_000) return IDLE_TIMER
  const p = v.pomodoro
  const pomodoro =
    p && (p.phase === 'work' || p.phase === 'break') && Number.isInteger(p.round) && p.round > 0 ? { phase: p.phase, round: p.round } : null
  const base = { ...IDLE_TIMER, label: typeof v.label === 'string' ? v.label.slice(0, 40) : '', durationMs: duration, pomodoro }
  if (status === 'running') {
    const endsAt = n(v.endsAt)
    return endsAt === null ? IDLE_TIMER : { ...base, status, endsAt, remainingMs: duration }
  }
  if (status === 'paused') {
    const r = n(v.remainingMs)
    return r === null ? IDLE_TIMER : { ...base, status, remainingMs: Math.min(r, duration) }
  }
  return { ...base, status: 'done', finishedAt: n(v.finishedAt) }
}
