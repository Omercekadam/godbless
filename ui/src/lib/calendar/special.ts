import { addDays, weekdayIndex, type DayKey } from './days'

// Resmi tatiller ve ozel gunler. Sabit tarihliler ile "mayisin ikinci pazari" gibiler hesaplanir; dini gunler
// Diyanet'in yayimladigi takvimden elle yazilir (hesap bir gun kayabiliyor). Tablo 2026-2030'u kapsar; disindaki
// yillarda dini gun gosterilmez.

// off: 'full' resmi tatil, 'half' ogleden sonra tatil, null: ozel gun.
export type Special = { name: string; off: 'full' | 'half' | null }

const FIXED: [string, string, Special['off']][] = [
  ['01-01', 'Yılbaşı', 'full'],
  ['02-14', 'Sevgililer Günü', null],
  ['03-08', 'Dünya Kadınlar Günü', null],
  ['03-14', 'Tıp Bayramı', null],
  ['03-18', 'Çanakkale Zaferi', null],
  ['03-21', 'Nevruz', null],
  ['04-23', 'Ulusal Egemenlik ve Çocuk Bayramı', 'full'],
  ['05-01', 'Emek ve Dayanışma Günü', 'full'],
  ['05-19', "Atatürk'ü Anma, Gençlik ve Spor Bayramı", 'full'],
  ['07-15', 'Demokrasi ve Millî Birlik Günü', 'full'],
  ['08-30', 'Zafer Bayramı', 'full'],
  ['10-28', 'Cumhuriyet Bayramı arifesi', 'half'],
  ['10-29', 'Cumhuriyet Bayramı', 'full'],
  ['11-10', "Atatürk'ü Anma Günü", null],
  ['11-24', 'Öğretmenler Günü', null],
  ['12-31', 'Yılbaşı gecesi', null],
]

// Kandiller aksamin gunuyle yazilir. Bayramlar ilk gunle: arife ve oteki gunler bundan turetilir.
const RAMAZAN = ['2026-03-20', '2027-03-09', '2028-02-26', '2029-02-14', '2030-02-04']
const KURBAN = ['2026-05-27', '2027-05-16', '2028-05-05', '2029-04-24', '2030-04-13']
const RELIGIOUS: Record<string, DayKey[]> = {
  'Regaip Kandili': ['2026-12-10', '2027-12-02', '2028-11-23', '2029-11-08', '2030-10-31'],
  'Miraç Kandili': ['2026-01-15', '2027-01-04', '2027-12-24', '2028-12-13', '2029-12-02', '2030-11-22'],
  'Berat Kandili': ['2026-02-02', '2027-01-22', '2028-01-11', '2028-12-30', '2029-12-20', '2030-12-09'],
  "Ramazan'ın başlangıcı": ['2026-02-19', '2027-02-08', '2028-01-28', '2029-01-16', '2030-01-05'],
  'Kadir Gecesi': ['2026-03-16', '2027-03-05', '2028-02-22', '2029-02-10', '2030-01-30'],
  'Hicri yılbaşı': ['2026-06-16', '2027-06-06', '2028-05-25', '2029-05-14', '2030-05-03'],
  'Aşure Günü': ['2026-06-25', '2027-06-15', '2028-06-03', '2029-05-23', '2030-05-12'],
  'Mevlid Kandili': ['2026-08-24', '2027-08-13', '2028-08-02', '2029-07-23', '2030-07-12'],
}

// Ayin n. pazari.
function sunday(year: number, month: string, n: number): DayKey {
  const first = `${year}-${month}-01`
  return addDays(first, 6 - weekdayIndex(first) + (n - 1) * 7)
}

const years = new Map<number, Map<DayKey, Special[]>>()

function specialsOf(year: number): Map<DayKey, Special[]> {
  const known = years.get(year)
  if (known) return known
  const all: [DayKey, Special][] = FIXED.map(([at, name, off]) => [`${year}-${at}`, { name, off }])
  all.push([sunday(year, '05', 2), { name: 'Anneler Günü', off: null }], [sunday(year, '06', 3), { name: 'Babalar Günü', off: null }])
  for (const [name, first, length] of [['Ramazan Bayramı', RAMAZAN, 3], ['Kurban Bayramı', KURBAN, 4]] as const) {
    const start = first.find((d) => d.startsWith(`${year}-`))
    if (!start) continue
    all.push([addDays(start, -1), { name: `${name} arifesi`, off: 'half' }])
    for (let i = 0; i < length; i++) all.push([addDays(start, i), { name: `${name} ${i + 1}. gün`, off: 'full' }])
  }
  for (const [name, list] of Object.entries(RELIGIOUS)) for (const d of list) if (d.startsWith(`${year}-`)) all.push([d, { name, off: null }])
  const map = new Map<DayKey, Special[]>()
  // Once resmi tatil yazilir.
  for (const [d, s] of all.sort((a, b) => Number(b[1].off !== null) - Number(a[1].off !== null))) map.set(d, [...(map.get(d) ?? []), s])
  years.set(year, map)
  return map
}

const NONE: Special[] = []
export const specialsOn = (day: DayKey): Special[] => specialsOf(Number(day.slice(0, 4))).get(day) ?? NONE

// from gunu dahil, count gun icindekiler; gun sirasiyla.
export function specialsWithin(from: DayKey, count: number): { text: string; due: DayKey }[] {
  return Array.from({ length: count }, (_, i) => addDays(from, i)).flatMap((due) => specialsOn(due).map((s) => ({ text: s.name, due })))
}

// Her ozel gunun bundan sonraki ilk tarihi (arama icin).
export function nextSpecials(today: DayKey): { text: string; due: DayKey }[] {
  const year = Number(today.slice(0, 4))
  const seen = new Set<string>()
  return [year, year + 1]
    .flatMap((y) => [...specialsOf(y)])
    .filter(([d]) => d >= today)
    .sort((a, b) => a[0].localeCompare(b[0]))
    .flatMap(([due, list]) => list.map((s) => ({ text: s.name, due })))
    .filter((s) => !seen.has(s.text) && seen.add(s.text))
}
