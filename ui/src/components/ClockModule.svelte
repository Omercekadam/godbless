<script lang="ts">
  import type { ModuleSize } from '../lib/profiles/profiles'
  import type { AppState } from '../lib/state/app.svelte'
  import { fetchWeather, type Weather } from '../lib/weather/weather'

  // Saat (spec 7): dakikada bir guncellenir (durumun "now" degeri dakika sinirina hizali); saniye yok.
  let { app, size, layout }: { app: AppState; size: ModuleSize; layout: 'strip' | 'full' } = $props()

  const time = new Intl.DateTimeFormat('tr-TR', { hour: '2-digit', minute: '2-digit' })
  const weekday = new Intl.DateTimeFormat('tr-TR', { weekday: 'long' })
  const dayMonth = new Intl.DateTimeFormat('tr-TR', { day: 'numeric', month: 'long' })

  const date = $derived(new Date(app.state.now))
  const showDate = $derived(layout === 'full' || size !== 's')

  // Hava durumu: sehir ayarliysa 30 dk'da bir Open-Meteo'dan (hata olursa son deger kalir).
  const city = $derived(app.state.settings.weatherCity)
  let weather = $state<Weather | null>(null)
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

<section class="module" class:inline={layout === 'strip' && size === 's'}>
  <div class="when">
    <span class="time num">{time.format(date)}</span>
    {#if showDate}<span class="date">{weekday.format(date)}, {dayMonth.format(date)}</span>{/if}
  </div>
  {#if weather}
    <div class="weather" title="{weather.place} · {weather.label}">
      <span class="now num"><span aria-hidden="true">{weather.icon}</span> {weather.temp}°</span>
      {#if showDate}
        <span class="sub">Hissedilen {weather.feels}° · {weather.hi}° / {weather.lo}°</span>
        {#if weather.rain}<span class="rain">Yağmur {weather.rain.hour}'te %{weather.rain.prob}</span>{/if}
      {/if}
    </div>
  {/if}
</section>

<style>
  .module {
    display: flex;
    justify-content: space-between;
    align-items: center;
    gap: 8px;
    padding: 8px 10px;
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
    text-align: right;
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
</style>
