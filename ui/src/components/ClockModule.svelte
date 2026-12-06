<script lang="ts">
  import type { ModuleSize } from '../lib/profiles/profiles'
  import type { AppState } from '../lib/state/app.svelte'

  // Saat (spec 7): dakikada bir guncellenir (durumun "now" degeri dakika sinirina hizali); saniye yok.
  let { app, size, layout }: { app: AppState; size: ModuleSize; layout: 'strip' | 'full' } = $props()

  const time = new Intl.DateTimeFormat('tr-TR', { hour: '2-digit', minute: '2-digit' })
  const weekday = new Intl.DateTimeFormat('tr-TR', { weekday: 'long' })
  const dayMonth = new Intl.DateTimeFormat('tr-TR', { day: 'numeric', month: 'long' })

  const date = $derived(new Date(app.state.now))
  const showDate = $derived(layout === 'full' || size !== 's')
</script>

<section class="module" class:inline={layout === 'strip' && size === 's'}>
  <span class="time num">{time.format(date)}</span>
  {#if showDate}<span class="date">{weekday.format(date)}, {dayMonth.format(date)}</span>{/if}
</section>

<style>
  .module {
    display: flex;
    flex-direction: column;
    gap: 4px;
    padding: 8px 10px;
  }
  .module.inline {
    flex-direction: row;
    align-items: baseline;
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
