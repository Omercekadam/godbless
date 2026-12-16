import { expect, test } from 'vitest'
import { addErrorText, comingEvents, groupByDay, nextEvents, timeOn, type CalendarEvent } from './events'

const ev = (title: string, day: string, start: string | null = null, end: string | null = null, endDay = day): CalendarEvent => ({ feed: 'f', day, endDay, start, end, title, place: null })
const T = '2026-12-18'

test('events are listed on every day they cover, all-day first', () => {
  const trip = ev('Gezi', '2026-12-17', null, null, '2026-12-19')
  const map = groupByDay([ev('Geç', T, '14:00', '15:00'), ev('Erken', T, '09:00', '10:00'), trip])
  expect(map.get(T)!.map((e) => e.title)).toEqual(['Gezi', 'Erken', 'Geç'])
  expect(map.get('2026-12-19')).toEqual([trip])
  expect(map.get('2026-12-20')).toBeUndefined()
})

test('the time fits the day of a long event', () => {
  expect(timeOn(ev('a', T, '14:00', '15:30'), T)).toBe('14:00–15:30')
  expect(timeOn(ev('a', T), T)).toBe('tüm gün')
  const night = ev('a', '2026-12-17', '22:00', '03:00', '2026-12-19')
  expect(['2026-12-17', T, '2026-12-19'].map((d) => timeOn(night, d))).toEqual(['22:00', 'tüm gün', '–03:00'])
})

test('coming events skip the finished ones and say when', () => {
  const events = [
    ev('Bitti', T, '08:00', '09:00'),
    ev('Sürüyor', T, '09:30', '11:00'),
    ev('Sonra', T, '14:00', '15:00'),
    ev('Tatil', T),
    ev('Gece', T, '23:00', '00:00'),
    ev('Yarın', '2026-12-19', '09:00'),
    ev('Uzak', '2026-12-25', '10:00'),
  ]
  const list = comingEvents(events, () => '#fff', T, '10:00', 2)
  expect(list.map((e) => `${e.text}: ${e.when}`)).toEqual(['Sürüyor: şimdi', 'Sonra: 14:00', 'Tatil: bugün', 'Gece: 23:00', 'Yarın: yarın 09:00'])
  expect(new Set(list.map((e) => e.key)).size).toBe(5)
})

test('search uses the next occurrence of a repeated event', () => {
  const events = [ev('Ders', '2026-12-11'), ev('Ders', '2026-12-25'), ev('Ders', '2027-01-01'), ev('Gezi', '2026-12-17', null, null, '2026-12-20')]
  expect(nextEvents(events, T)).toEqual([
    { text: 'Ders', due: '2026-12-25' },
    { text: 'Gezi', due: T },
  ])
})

test('a wrong address explains which one to copy', () => {
  expect(addErrorText('address', 'https://calendar.google.com/calendar/u/0/r')).toContain('gizli adres')
  expect(addErrorText('address', 'https://www.icloud.com/calendar/')).toContain('webcal')
  expect(addErrorText('gone', 'https://calendar.google.com/calendar/ical/a/public/basic.ics')).toContain('herkese açık değil')
  expect(addErrorText('busy', 'https://calendar.google.com/calendar/ical/a/public/basic.ics')).toContain('/private-')
})
