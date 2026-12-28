// Saat kartinda hava durumu: Open-Meteo (anahtarsiz). Yalnizca sehir adi ve koordinat gider; sonuc bellekte.

// Simge adi (components/WeatherIcon.svelte).
export type Sky = 'clear' | 'partly' | 'cloud' | 'fog' | 'rain' | 'snow' | 'storm'

export type Weather = {
  place: string
  temp: number
  feels: number
  hi: number
  lo: number
  icon: Sky
  label: string
  rain: { hour: string; prob: number } | null
  wind: { kmh: number; dir: string } | null
  humidity: number | null
  // Yarindan baslayan en fazla 5 gun.
  days: WeatherDay[]
}

// Yerin koordinati ve saat dilimi: gunun ayrintili sayfasini acmak icin.
export type Place = { lat: number; lon: number; tz: string }

export type WeatherDay = { date: string; name: string; icon: Sky | null; label: string; hi: number; lo: number; rain: number | null; wind: number | null }

export function describe(code: number): { icon: Sky; label: string } {
  if (code === 0) return { icon: 'clear', label: 'Açık' }
  if (code <= 2) return { icon: 'partly', label: 'Parçalı bulutlu' }
  if (code === 3) return { icon: 'cloud', label: 'Kapalı' }
  if (code <= 48) return { icon: 'fog', label: 'Sisli' }
  if (code <= 67 || (code >= 80 && code <= 82)) return { icon: 'rain', label: 'Yağmurlu' }
  if (code <= 77 || code === 85 || code === 86) return { icon: 'snow', label: 'Karlı' }
  return { icon: 'storm', label: 'Fırtınalı' }
}

const DIRECTIONS = ['kuzey', 'kuzeydoğu', 'doğu', 'güneydoğu', 'güney', 'güneybatı', 'batı', 'kuzeybatı']
// Ruzgarin estigi yon.
export const compass = (deg: number) => DIRECTIONS[Math.round(deg / 45) % 8]

type Maybe = number | null | undefined
const round = (v: Maybe) => (typeof v === 'number' ? Math.round(v) : null)

// Sonradan eklenen alanlar istege bagli: gelmeyen alan yalnizca kendi satirini gizler.
type Forecast = {
  current: {
    temperature_2m: number
    apparent_temperature: number
    weather_code: number
    wind_speed_10m?: Maybe
    wind_direction_10m?: Maybe
    relative_humidity_2m?: Maybe
  }
  hourly: { time: string[]; precipitation_probability: (number | null)[] }
  daily: {
    time?: string[]
    temperature_2m_max: Maybe[]
    temperature_2m_min: Maybe[]
    weather_code?: Maybe[]
    precipitation_probability_max?: Maybe[]
    wind_speed_10m_max?: Maybe[]
  }
}

const shortDay = new Intl.DateTimeFormat('tr-TR', { weekday: 'short', timeZone: 'UTC' })

function nextDays(d: Forecast['daily'], today: string): WeatherDay[] {
  return (d.time ?? [])
    .flatMap((date, i): WeatherDay[] => {
      const hi = round(d.temperature_2m_max[i])
      const lo = round(d.temperature_2m_min[i])
      if (date <= today || hi === null || lo === null) return []
      const code = d.weather_code?.[i]
      return [
        {
          date,
          name: shortDay.format(new Date(`${date}T00:00:00Z`)),
          ...(typeof code === 'number' ? describe(code) : { icon: null, label: '' }),
          hi,
          lo,
          rain: round(d.precipitation_probability_max?.[i]),
          wind: round(d.wind_speed_10m_max?.[i]),
        },
      ]
    })
    .slice(0, 5)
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
  const kmh = round(f.current.wind_speed_10m)
  const deg = f.current.wind_direction_10m
  return {
    place,
    temp: r(f.current.temperature_2m),
    feels: r(f.current.apparent_temperature),
    hi: r(f.daily.temperature_2m_max[0] ?? f.current.temperature_2m),
    lo: r(f.daily.temperature_2m_min[0] ?? f.current.temperature_2m),
    ...describe(f.current.weather_code),
    rain,
    wind: kmh !== null && typeof deg === 'number' ? { kmh, dir: compass(deg) } : null,
    humidity: round(f.current.relative_humidity_2m),
    days: nextDays(f.daily, nowLocal.slice(0, 10)),
  }
}

const cache = new Map<string, Place & { name: string }>()

const localDate = (tz: string, now: Date) =>
  new Intl.DateTimeFormat('sv-SE', { timeZone: tz, year: 'numeric', month: '2-digit', day: '2-digit' }).format(now)

// Gunun oradaki tarihe gore sirasi: 1 bugun, 2 yarin (veri gece yarisindan once alinmis olabilir).
export const dayNumber = (date: string, tz: string, now = new Date()) =>
  Math.min(14, Math.max(1, Math.round((Date.parse(date) - Date.parse(localDate(tz, now))) / 86_400_000) + 1))

export async function fetchWeather(city: string, now = new Date()): Promise<(Weather & { at: Place }) | null> {
  let geo = cache.get(city)
  if (!geo) {
    const g = await fetch(`https://geocoding-api.open-meteo.com/v1/search?name=${encodeURIComponent(city)}&count=1&language=tr`)
    const hit = (await g.json()).results?.[0]
    if (!hit) return null
    geo = { lat: hit.latitude, lon: hit.longitude, name: hit.name, tz: hit.timezone }
    cache.set(city, geo)
  }
  const q = `latitude=${geo.lat}&longitude=${geo.lon}&current=temperature_2m,apparent_temperature,weather_code,wind_speed_10m,wind_direction_10m,relative_humidity_2m&hourly=precipitation_probability&daily=temperature_2m_max,temperature_2m_min,weather_code,precipitation_probability_max,wind_speed_10m_max&timezone=auto&forecast_days=6`
  const f = (await (await fetch(`https://api.open-meteo.com/v1/forecast?${q}`)).json()) as Forecast
  const local = new Intl.DateTimeFormat('sv-SE', { timeZone: geo.tz, year: 'numeric', month: '2-digit', day: '2-digit', hour: '2-digit', minute: '2-digit' })
    .format(now)
    .replace(' ', 'T')
  return { ...summarize(f, geo.name, local), at: { lat: geo.lat, lon: geo.lon, tz: geo.tz } }
}
