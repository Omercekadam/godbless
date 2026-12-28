<script lang="ts">
  import type { ModuleSize } from '../lib/profiles/profiles'
  import type { AppState } from '../lib/state/app.svelte'
  import { dayNumber, fetchWeather } from '../lib/weather/weather'
  import WeatherIcon from './WeatherIcon.svelte'

  // Saat (spec 7): dakikada bir guncellenir (durumun "now" degeri dakika sinirina hizali); saniye yok.
  let { app, size, layout }: { app: AppState; size: ModuleSize; layout: 'strip' | 'full' } = $props()

  const time = new Intl.DateTimeFormat('tr-TR', { hour: '2-digit', minute: '2-digit' })
  const weekday = new Intl.DateTimeFormat('tr-TR', { weekday: 'long' })
  const dayMonth = new Intl.DateTimeFormat('tr-TR', { day: 'numeric', month: 'long' })

  const date = $derived(new Date(app.state.now))
  const showDate = $derived(layout === 'full' || size !== 's')

  // Hava durumu: sehir ayarliysa 30 dk'da bir Open-Meteo'dan (hata olursa son deger kalir).
  const city = $derived(app.state.settings.weatherCity)
  let weather = $state<Awaited<ReturnType<typeof fetchWeather>>>(null)
  // Ayrintilar (ruzgar, nem, gunlerin yagis ve ruzgari; seritte gunlerin kendisi) tiklayinca acilir, kaydedilmez.
  let opened = $state(false)
  const large = $derived(layout === 'full' && size === 'l')
  // L'de ayrintilar hep acik.
  const open = $derived(opened || large)
  const STRONG_WIND = 40
  // Gunun saat saat tahmini tarayicida acilir; tarih verilmezse bugun.
  const openDay = (date?: string) => {
    if (!weather) return
    const { lat, lon, tz } = weather.at
    app.openWeatherDay(lat, lon, date ? dayNumber(date, tz) : 1)
  }
  $effect(() => {
    const c = city
    weather = null
    if (!c) return
    let live = true
    const load = () => fetchWeather(c).then((w) => live && (weather = w), () => {})
    void load()
    const t = setInterval(load, 30 * 60_000)
    return () => {
      live = false
      clearInterval(t)
    }
  })
</script>

<section class="module" class:large>
  <div class="head" class:inline={layout === 'strip' && size === 's'}>
    <div class="when">
      <span class="time num">{time.format(date)}</span>
      {#if showDate}<span class="date">{weekday.format(date)}, {dayMonth.format(date)}</span>{/if}
    </div>
    {#if weather}
      <button
        type="button"
        class="weather"
        title="{weather.place} · {weather.label}"
        aria-label="Hava ayrıntıları: {weather.label}, {weather.temp}°"
        aria-expanded={open}
        onclick={() => (opened = !opened)}
      >
        <span class="now num"><WeatherIcon kind={weather.icon} /> {weather.temp}°</span>
        {#if showDate}
          <span class="sub">Hissedilen {weather.feels}° · {weather.hi}° / {weather.lo}°</span>
          {#if weather.rain}<span class="rain">Yağmur {weather.rain.hour}'te %{weather.rain.prob}</span>{/if}
        {/if}
      </button>
    {/if}
  </div>
  {#if weather}
    {#if open || (weather.wind && weather.wind.kmh >= STRONG_WIND)}
      <p class="extra" class:strong={!!weather.wind && weather.wind.kmh >= STRONG_WIND}>
        {#if weather.wind}<span>Rüzgâr {weather.wind.kmh} km/sa {weather.wind.dir}</span>{/if}
        {#if open && weather.humidity !== null}<span>Nem %{weather.humidity}</span>{/if}
        {#if open}<button type="button" class="today" title="Tarayıcıda aç" onclick={() => openDay()}>Bugün saat saat</button>{/if}
      </p>
    {/if}
    {#if weather.days.length > 0 && (open || (layout === 'full' && size !== 's'))}
      <ul class="days">
        {#each weather.days as d (d.name)}
          <li>
            <button type="button" class="day" title="{d.label ? `${d.label} · ` : ''}Saat saat tahmini tarayıcıda aç" aria-label="{d.name}: {d.label} {d.hi}° / {d.lo}°, saat saat tahmini aç" onclick={() => openDay(d.date)}>
              <span class="sub">{d.name}</span>
              <span class="icon">{#if d.icon}<WeatherIcon kind={d.icon} />{/if}</span>
              <span class="num">{d.hi}° <span class="sub">{d.lo}°</span></span>
              {#if open}
                {#if d.rain !== null}<span class="rain" title="Yağış ihtimali">%{d.rain}</span>{/if}
                {#if d.wind !== null}<span class="sub" title="En yüksek rüzgâr">{d.wind} km/sa</span>{/if}
              {/if}
            </button>
          </li>
        {/each}
      </ul>
    {/if}
  {/if}
</section>

<style>
  .module {
    display: flex;
    flex-direction: column;
    gap: 8px;
    padding: 8px 10px;
  }
  .head {
    display: flex;
    justify-content: space-between;
    align-items: center;
    gap: 8px;
  }
  .when {
    display: flex;
    flex-direction: column;
    gap: 4px;
    min-width: 0;
  }
  .inline .when {
    flex-direction: row;
    align-items: baseline;
  }
  .weather {
    display: flex;
    flex-direction: column;
    align-items: flex-end;
    gap: 2px;
    padding: 0;
    border: 0;
    background: none;
    color: inherit;
    font: inherit;
    text-align: right;
    text-shadow: inherit;
    cursor: pointer;
  }
  .extra {
    display: flex;
    justify-content: flex-end;
    gap: 12px;
    margin: 0;
    color: var(--muted);
    font-size: 12px;
  }
  .extra.strong {
    color: var(--accent);
  }
  .days {
    display: grid;
    grid-auto-flow: column;
    grid-auto-columns: minmax(0, 1fr);
    gap: 4px;
    margin: 0;
    padding: 0;
    list-style: none;
  }
  .days li {
    min-width: 0;
  }
  .today {
    padding: 0;
    border: 0;
    background: none;
    color: var(--text);
    font: inherit;
    text-decoration: underline;
    text-shadow: inherit;
    cursor: pointer;
  }
  .day {
    display: flex;
    width: 100%;
    padding: 2px 0;
    border: 0;
    border-radius: 8px;
    background: none;
    color: inherit;
    font-family: inherit;
    text-shadow: inherit;
    cursor: pointer;
    flex-direction: column;
    align-items: center;
    gap: 2px;
    min-width: 0;
    font-size: 13px;
    white-space: nowrap;
  }
  .icon {
    font-size: 18px;
    line-height: 1.2;
  }
  .now {
    font-size: 20px;
    font-weight: 700;
    white-space: nowrap;
  }
  .sub {
    color: var(--muted);
    font-size: 12px;
  }
  .rain {
    color: var(--accent);
    font-size: 12px;
  }
  .time {
    font-family: var(--font-clock);
    font-weight: var(--weight-num);
    font-size: var(--clock-size);
    line-height: 1;
  }
  .inline .time {
    font-size: 22px;
  }
  .date {
    color: var(--muted);
  }
  .large .time {
    font-size: calc(var(--clock-size) * 1.6);
  }
  .large .now {
    font-size: 30px;
  }
  .large .icon {
    font-size: 28px;
  }
  .day:hover {
    background: color-mix(in srgb, currentColor 10%, transparent);
  }
  .large .day {
    font-size: 15px;
  }
</style>
