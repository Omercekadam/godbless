// Saat kartinda hava durumu: Open-Meteo (anahtarsiz). Yalnizca sehir adi ve koordinat gider; sonuc bellekte.

export type Weather = {
  place: string
  temp: number
  feels: number
  hi: number
  lo: number
  icon: string
  label: string
  rain: { hour: string; prob: number } | null
}

export function describe(code: number): { icon: string; label: string } {
  if (code === 0) return { icon: '☀️', label: 'Açık' }
  if (code <= 2) return { icon: '⛅', label: 'Parçalı bulutlu' }
  if (code === 3) return { icon: '☁️', label: 'Kapalı' }
  if (code <= 48) return { icon: '🌫️', label: 'Sisli' }
  if (code <= 67 || (code >= 80 && code <= 82)) return { icon: '🌧️', label: 'Yağmurlu' }
  if (code <= 77 || code === 85 || code === 86) return { icon: '🌨️', label: 'Karlı' }
  return { icon: '⛈️', label: 'Fırtınalı' }
}

type Forecast = {
  current: { temperature_2m: number; apparent_temperature: number; weather_code: number }
  hourly: { time: string[]; precipitation_probability: (number | null)[] }
  daily: { temperature_2m_max: number[]; temperature_2m_min: number[] }
}

// nowLocal: konumun yerel saatiyle "YYYY-MM-DDTHH:mm" (Open-Meteo timezone=auto ile ayni bicim).
export function summarize(f: Forecast, place: string, nowLocal: string): Weather {
  const hourNow = nowLocal.slice(0, 13)
  let rain: Weather['rain'] = null
  const start = f.hourly.time.findIndex((t) => t.slice(0, 13) >= hourNow)
  if (start >= 0)
    for (let i = start; i < Math.min(start + 24, f.hourly.time.length); i++) {
      const p = f.hourly.precipitation_probability[i] ?? 0
      if (p >= 50) {
        rain = { hour: f.hourly.time[i].slice(11, 16), prob: p }
        break
      }
    }
  const r = Math.round
  return {
    place,
    temp: r(f.current.temperature_2m),
    feels: r(f.current.apparent_temperature),
    hi: r(f.daily.temperature_2m_max[0]),
    lo: r(f.daily.temperature_2m_min[0]),
    ...describe(f.current.weather_code),
    rain,
  }
}

const cache = new Map<string, { lat: number; lon: number; name: string; tz: string }>()

export async function fetchWeather(city: string, now = new Date()): Promise<Weather | null> {
  let geo = cache.get(city)
  if (!geo) {
    const g = await fetch(`https://geocoding-api.open-meteo.com/v1/search?name=${encodeURIComponent(city)}&count=1&language=tr`)
    const hit = (await g.json()).results?.[0]
    if (!hit) return null
    geo = { lat: hit.latitude, lon: hit.longitude, name: hit.name, tz: hit.timezone }
    cache.set(city, geo)
  }
  const q = `latitude=${geo.lat}&longitude=${geo.lon}&current=temperature_2m,apparent_temperature,weather_code&hourly=precipitation_probability&daily=temperature_2m_max,temperature_2m_min&timezone=auto&forecast_days=2`
  const f = (await (await fetch(`https://api.open-meteo.com/v1/forecast?${q}`)).json()) as Forecast
  const local = new Intl.DateTimeFormat('sv-SE', { timeZone: geo.tz, year: 'numeric', month: '2-digit', day: '2-digit', hour: '2-digit', minute: '2-digit' })
    .format(now)
    .replace(' ', 'T')
  return summarize(f, geo.name, local)
}
