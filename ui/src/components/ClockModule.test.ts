import { fireEvent, render } from '@testing-library/svelte'
import { afterEach, describe, expect, test, vi } from 'vitest'
import { createPersist } from '../lib/settings/persist'
import { createAppState, type AppState } from '../lib/state/app.svelte'
import { fakeHost, flush } from '../test/fakeHost'
import type { Weather } from '../lib/weather/weather'
import ClockModule from './ClockModule.svelte'

const inDays = (n: number) => new Date(Date.now() + n * 86_400_000).toISOString().slice(0, 10)
const day = (name: string, i: number) => ({ date: inDays(i + 1), name, icon: 'clear' as const, label: 'Açık', hi: 12, lo: 4, rain: 80, wind: 31 })
const base: Weather = {
  place: 'İstanbul', temp: 8, feels: 5, hi: 11, lo: 4, icon: 'cloud' as const, label: 'Kapalı', rain: null,
  wind: { kmh: 23, dir: 'kuzeydoğu' }, humidity: 71, days: ['Pzt', 'Sal', 'Çar', 'Per', 'Cum'].map(day),
}
const source = vi.hoisted(() => ({ weather: null as unknown }))
vi.mock('../lib/weather/weather', async (original) => ({
  ...(await original<typeof import('../lib/weather/weather')>()),
  fetchWeather: () => Promise.resolve({ ...(source.weather as Weather), at: { lat: 41.01, lon: 28.95, tz: 'UTC' } }),
}))

let app: AppState | null = null
afterEach(() => {
  app?.destroy()
  app = null
})

async function shown(layout: 'strip' | 'full', weather: Weather = base) {
  source.weather = weather
  const host = fakeHost({ settings: { firstRunDone: true, weatherCity: 'İstanbul' } })
  app = createAppState(host.bridge, createPersist(host.bridge, 0))
  await app.start()
  await flush()
  const view = render(ClockModule, { app, size: 'm', layout })
  await flush()
  return Object.assign(view, { host })
}

describe('saat kartinda hava', () => {
  test('full_layout_always_shows_days_and_click_opens_details', async () => {
    const view = await shown('full')
    expect(view.getByText('Pzt')).toBeTruthy()
    expect(view.queryByText(/kuzeydoğu/)).toBeNull()
    await fireEvent.click(view.getByRole('button', { name: /Hava ayrıntıları/ }))
    expect(view.getByText('Rüzgâr 23 km/sa kuzeydoğu')).toBeTruthy()
    expect(view.getByText('Nem %71')).toBeTruthy()
    expect(view.getAllByText('%80')).toHaveLength(5)
    expect(view.getAllByText('31 km/sa')).toHaveLength(5)
  })

  test('clicking_a_day_opens_that_day_and_today_is_in_the_details', async () => {
    const view = await shown('full')
    await fireEvent.click(view.getByRole('button', { name: /^Çar:/ }))
    await fireEvent.click(view.getByRole('button', { name: /Hava ayrıntıları/ }))
    await fireEvent.click(view.getByRole('button', { name: 'Bugün saat saat' }))
    const at = { lat: 41.01, lon: 28.95 }
    expect(view.host.sent('weather.openDay').map((m) => m.data)).toEqual([{ ...at, day: 4 }, { ...at, day: 1 }])
  })

  test('strip_shows_days_only_after_click', async () => {
    const view = await shown('strip')
    expect(view.queryByText('Pzt')).toBeNull()
    const button = view.getByRole('button', { name: /Hava ayrıntıları/ })
    expect(button.getAttribute('aria-expanded')).toBe('false')
    await fireEvent.click(button)
    expect(view.getByText('Pzt')).toBeTruthy()
    await fireEvent.click(button)
    expect(view.queryByText('Pzt')).toBeNull()
  })

  test('strong_wind_is_visible_while_collapsed', async () => {
    const calm = await shown('strip', { ...base, wind: { kmh: 39, dir: 'batı' } })
    expect(calm.queryByText(/Rüzgâr/)).toBeNull()
    calm.unmount()
    app?.destroy()
    const strong = await shown('strip', { ...base, wind: { kmh: 40, dir: 'batı' } })
    expect(strong.getByText('Rüzgâr 40 km/sa batı')).toBeTruthy()
  })

  test('missing_pieces_are_left_out', async () => {
    const view = await shown('full', { ...base, wind: null, humidity: null, days: [] })
    await fireEvent.click(view.getByRole('button', { name: /Hava ayrıntıları/ }))
    expect(view.queryByText(/Rüzgâr|Nem/)).toBeNull()
    expect(view.getByText(/8°/)).toBeTruthy()
  })
})
