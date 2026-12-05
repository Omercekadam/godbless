// Hatirlatma motoru ve erteleme (spec 6.7). Faz 2'de kartlar ve zamanlayici da bunu kullanir.
// Ertelemeler diske yazilir ama mesaj metni tasimaz: yalnizca uygulama · sohbet · zaman.

export type Snooze = { key: string; app: string; conversation: string; until: number }

export type SnoozeChoice = '15m' | '1h' | 'evening' | { at: string }

export type Reminders = { pending: Snooze[]; due: Snooze[] }

export const EMPTY_REMINDERS: Reminders = { pending: [], due: [] }

// Karttan erteleme kaydi: yalnizca izin verilen alanlar kopyalanir (kart metni sizmasin).
export function snoozeFor(card: { key: string; app: string; conversation: string }, until: number): Snooze {
  return { key: card.key, app: card.app, conversation: card.conversation, until }
}

function todayAt(now: Date, hours: number, minutes: number): Date {
  const d = new Date(now)
  d.setHours(hours, minutes, 0, 0)
  if (d.getTime() <= now.getTime()) d.setDate(d.getDate() + 1)
  return d
}

export function snoozeUntil(choice: SnoozeChoice, now: Date, eveningHour = 19): number {
  if (choice === '15m') return now.getTime() + 15 * 60_000
  if (choice === '1h') return now.getTime() + 60 * 60_000
  if (choice === 'evening') return todayAt(now, eveningHour, 0).getTime()
  const [h, m] = choice.at.split(':').map(Number)
  return todayAt(now, h, m).getTime()
}

export function addSnooze(r: Reminders, s: Snooze): Reminders {
  return { pending: [...r.pending.filter((p) => p.key !== s.key), s], due: r.due.filter((d) => d.key !== s.key) }
}

export function cancel(r: Reminders, key: string): Reminders {
  return { pending: r.pending.filter((p) => p.key !== key), due: r.due.filter((d) => d.key !== key) }
}

// Suresi dolanlar (uyku sonrasi birikmis olanlar dahil) tek seferde due'ya gecer.
export function tick(r: Reminders, now: number): Reminders {
  const ready = r.pending.filter((p) => p.until <= now)
  if (ready.length === 0) return r
  return { pending: r.pending.filter((p) => p.until > now), due: [...r.due, ...ready] }
}

export function acknowledge(r: Reminders, key: string): Reminders {
  return { pending: r.pending, due: r.due.filter((d) => d.key !== key) }
}

export function nextAt(r: Reminders): number | null {
  return r.pending.length === 0 ? null : Math.min(...r.pending.map((p) => p.until))
}

export function isSnoozed(r: Reminders, key: string): boolean {
  return r.pending.some((p) => p.key === key)
}
