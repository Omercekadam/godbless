import { describe as group, expect, test } from 'vitest'
import { compass, dayNumber, describe, summarize } from './weather'

// 2026-12-06 pazar.
const f = {
  current: { temperature_2m: 7.6, apparent_temperature: 5.4, weather_code: 3, wind_speed_10m: 22.6, wind_direction_10m: 23, relative_humidity_2m: 71 },
  hourly: { time: ['2026-12-06T20:00', '2026-12-06T21:00', '2026-12-06T22:00', '2026-12-06T23:00'], precipitation_probability: [80, 20, 40, 70] },
  daily: {
    time: ['2026-12-06', '2026-12-07', '2026-12-08', '2026-12-09', '2026-12-10', '2026-12-11'],
    temperature_2m_max: [11.2, 12.4, 9, 8, 7, 6],
    temperature_2m_min: [3.6, 4.4, 2, 1, 0, -1.4],
    weather_code: [3, 61, 0, 3, 71, 95],
    precipitation_probability_max: [70, 80, 0, 10, 60, 90],
    wind_speed_10m_max: [20, 31.4, 10, 12, 15, 55],
  },
}

group('weather', () => {
  test('summary rounds and finds the next likely rain from the current hour', () => {
    const w = summarize(f, 'İstanbul', '2026-12-06T21:15')
    expect(w).toMatchObject({
      place: 'İstanbul', temp: 8, feels: 5, hi: 11, lo: 4, icon: 'cloud', label: 'Kapalı', rain: { hour: '23:00', prob: 70 },
      wind: { kmh: 23, dir: 'kuzeydoğu' }, humidity: 71,
    })
  })
  test('five days start tomorrow', () => {
    const { days } = summarize(f, 'x', '2026-12-06T21:15')
    expect(days.map((d) => d.name)).toEqual(['Pzt', 'Sal', 'Çar', 'Per', 'Cum'])
    expect(days[0]).toEqual({ date: '2026-12-07', name: 'Pzt', icon: 'rain', label: 'Yağmurlu', hi: 12, lo: 4, rain: 80, wind: 31 })
    expect(days[4].lo).toBe(-1)
  })
  test('after midnight the stale first day is skipped', () => {
    expect(summarize(f, 'x', '2026-12-07T00:10').days.map((d) => d.name)).toEqual(['Sal', 'Çar', 'Per', 'Cum'])
  })
  test('missing fields hide only that piece', () => {
    const w = summarize(
      {
        current: { temperature_2m: 7.6, apparent_temperature: 5.4, weather_code: 3, wind_speed_10m: null },
        hourly: f.hourly,
        daily: { time: f.daily.time, temperature_2m_max: [11, 12, null, 8, 7, 6], temperature_2m_min: [3, 4, 2, 1, 0, -1] },
      },
      'x',
      '2026-12-06T21:15',
    )
    expect(w).toMatchObject({ temp: 8, wind: null, humidity: null })
    expect(w.days.map((d) => d.name)).toEqual(['Pzt', 'Çar', 'Per', 'Cum'])
    expect(w.days[0]).toEqual({ date: '2026-12-07', name: 'Pzt', icon: null, label: '', hi: 12, lo: 4, rain: null, wind: null })
    expect(summarize({ ...f, daily: { temperature_2m_max: [11], temperature_2m_min: [3] } }, 'x', '2026-12-06T21:15').days).toEqual([])
  })
  test('a clicked day is counted from today over there, even with data from before midnight', () => {
    const late = new Date('2026-12-06T20:50:00Z')
    expect(dayNumber('2026-12-07', 'Europe/Istanbul', late)).toBe(2)
    expect(dayNumber('2026-12-07', 'Europe/Istanbul', new Date('2026-12-06T21:10:00Z'))).toBe(1)
    expect(dayNumber('2026-12-07', 'Australia/Sydney', late)).toBe(1)
    expect(dayNumber('2026-12-06', 'Australia/Sydney', late)).toBe(1)
  })
  test('compass names eight directions', () => {
    expect([0, 23, 90, 180, 270, 337, 350].map(compass)).toEqual(['kuzey', 'kuzeydoğu', 'doğu', 'güney', 'batı', 'kuzeybatı', 'kuzey'])
  })
  test('no rain at 50% or more gives null', () => {
    expect(summarize({ ...f, hourly: { ...f.hourly, precipitation_probability: [0, 10, 49, null] } }, 'x', '2026-12-06T20:00').rain).toBeNull()
  })
  test('codes map to icons', () => {
    expect(describe(0).icon).toBe('clear')
    expect([1, 45, 48, 73, 81, 86].map((c) => describe(c).icon)).toEqual(['partly', 'fog', 'fog', 'snow', 'rain', 'snow'])
    expect(describe(61).label).toBe('Yağmurlu')
    expect(describe(95).label).toBe('Fırtınalı')
  })
})
