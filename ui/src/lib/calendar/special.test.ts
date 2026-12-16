import { expect, test } from 'vitest'
import { searchCalendar } from './search'
import { nextSpecials, specialsOn, specialsWithin } from './special'

const names = (d: string) => specialsOn(d).map((s) => s.name)

test.each([
  ['2027-01-01', 'Yılbaşı'],
  ['2027-02-14', 'Sevgililer Günü'],
  ['2026-05-10', 'Anneler Günü'],
  ['2027-05-09', 'Anneler Günü'],
  ['2026-06-21', 'Babalar Günü'],
  ['2027-06-20', 'Babalar Günü'],
  ['2027-03-08', 'Ramazan Bayramı arifesi'],
  ['2027-03-11', 'Ramazan Bayramı 3. gün'],
  ['2027-05-15', 'Kurban Bayramı arifesi'],
  ['2027-03-05', 'Kadir Gecesi'],
  ['2027-12-24', 'Miraç Kandili'],
  ['2040-10-29', 'Cumhuriyet Bayramı'],
])('%s is %s', (d, name) => expect(names(d)).toContain(name))

test('ordinary days and years outside the religious table are empty', () => {
  expect(names('2027-03-12')).toEqual([])
  expect(specialsWithin('2031-01-01', 365).some((s) => s.text.includes('Ramazan'))).toBe(false)
})

test('days that share a date are both kept, the official holiday first', () => {
  expect(names('2027-05-19')).toEqual(["Atatürk'ü Anma, Gençlik ve Spor Bayramı", 'Kurban Bayramı 4. gün'])
  expect(names('2029-02-14')).toEqual(['Ramazan Bayramı 1. gün', 'Sevgililer Günü'])
  expect(specialsOn('2027-10-28')[0].off).toBe('half')
})

// Bayram Ramazan'in 29 ya da 30 gunu ardindan gelir, Kadir Gecesi 26'sinin aksamidir: elle yazilan tablo denetlenir.
test.each([2026, 2027, 2028, 2029, 2030])('religious dates of %i agree with each other', (year) => {
  const all = specialsWithin(`${year}-01-01`, 365)
  const at = (name: string) => Date.parse(all.find((s) => s.text === name)!.due) / 86_400_000
  expect([29, 30]).toContain(at('Ramazan Bayramı 1. gün') - at("Ramazan'ın başlangıcı"))
  expect(at('Kadir Gecesi') - at("Ramazan'ın başlangıcı")).toBe(25)
  expect(at('Kurban Bayramı 1. gün') - at('Ramazan Bayramı 1. gün')).toBeGreaterThanOrEqual(67)
  expect(at('Kurban Bayramı 1. gün') - at('Ramazan Bayramı 1. gün')).toBeLessThanOrEqual(70)
  expect(at('Aşure Günü') - at('Hicri yılbaşı')).toBe(9)
})

test('search finds the next occurrence by name', () => {
  const found = (q: string) => searchCalendar(q, '2026-12-16', nextSpecials('2026-12-16')).map((h) => h.day)
  expect(found('anneler')).toEqual(['2027-05-09'])
  expect(found('sevgililer gunu')).toEqual(['2027-02-14'])
  expect(found('ramazan bay')[0]).toBe('2027-03-08')
})
