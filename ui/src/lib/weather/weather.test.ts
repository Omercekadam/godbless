import { describe as group, expect, test } from 'vitest'
import { describe, summarize } from './weather'

const f = {
  current: { temperature_2m: 7.6, apparent_temperature: 5.4, weather_code: 3 },
  hourly: { time: ['2026-12-06T20:00', '2026-12-06T21:00', '2026-12-06T22:00', '2026-12-06T23:00'], precipitation_probability: [80, 20, 40, 70] },
  daily: { temperature_2m_max: [11.2], temperature_2m_min: [3.6] },
}

group('weather', () => {
  test('summary rounds and finds the next likely rain from the current hour', () => {
    expect(summarize(f, 'İstanbul', '2026-12-06T21:15')).toEqual({
      place: 'İstanbul', temp: 8, feels: 5, hi: 11, lo: 4, icon: '☁️', label: 'Kapalı', rain: { hour: '23:00', prob: 70 },
    })
  })
  test('no rain at 50% or more gives null', () => {
    expect(summarize({ ...f, hourly: { ...f.hourly, precipitation_probability: [0, 10, 49, null] } }, 'x', '2026-12-06T20:00').rain).toBeNull()
  })
  test('codes map to icons', () => {
    expect(describe(0).icon).toBe('☀️')
    expect(describe(61).label).toBe('Yağmurlu')
    expect(describe(95).label).toBe('Fırtınalı')
  })
})
