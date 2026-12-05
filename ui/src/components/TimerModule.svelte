<script lang="ts">
  import type { ModuleSize } from '../lib/profiles/profiles'
  import type { AppState } from '../lib/state/app.svelte'
  import { format, PRESETS_MIN, remaining } from '../lib/timer/timer'

  // Zamanlayici / pomodoro (spec 7): seritte calisan sayac; tamda hazir sureler ve pomodoro 25/5.
  // Bitince kart vurgulanir (kenar + "Bitti"); ses istege bagli (Ayarlar). Windows bildirimi yok.
  let { app, size, layout }: { app: AppState; size: ModuleSize; layout: 'strip' | 'full' } = $props()

  const t = $derived(app.state.timer)
  const left = $derived(remaining(t, app.state.timerNow))
  const compact = $derived(layout === 'strip' || size === 's')
  const phaseText = $derived(t.pomodoro ? `${t.pomodoro.phase === 'work' ? 'Odak' : 'Mola'} · ${t.pomodoro.round}. tur` : t.label)
</script>

<section class="module" class:done={t.status === 'done'} class:compact>
  {#if t.status === 'idle'}
    {#if compact && layout === 'strip'}
      <div class="row">
        <span class="label">Zamanlayıcı</span>
        <button type="button" class="chip" onclick={app.timer.pomodoro}>25/5</button>
        <button type="button" class="chip" onclick={() => app.timer.start(10)}>10 dk</button>
      </div>
    {:else}
      <span class="label">Zamanlayıcı</span>
      <div class="presets">
        {#each PRESETS_MIN as m (m)}
          <button type="button" class="chip num" onclick={() => app.timer.start(m)}>{m} dk</button>
        {/each}
        <button type="button" class="chip" onclick={app.timer.pomodoro}>Pomodoro 25/5</button>
      </div>
    {/if}
  {:else if t.status === 'done'}
    <div class="row">
      <span class="tag">Bitti</span>
      {#if phaseText}<span class="muted">{phaseText}</span>{/if}
    </div>
    <div class="row">
      {#if t.pomodoro}
        <button type="button" class="chip" onclick={app.timer.next}>{t.pomodoro.phase === 'work' ? 'Molaya başla' : 'Sonraki tur'}</button>
      {/if}
      <button type="button" class="chip" onclick={app.timer.reset}>Tamam</button>
    </div>
  {:else}
    <div class="row">
      <span class="time num">{format(left)}</span>
      {#if phaseText && !compact}<span class="muted">{phaseText}</span>{/if}
    </div>
    <div class="row">
      {#if t.status === 'running'}
        <button type="button" class="chip" onclick={app.timer.pause}>Duraklat</button>
      {:else}
        <button type="button" class="chip" onclick={app.timer.resume}>Devam</button>
      {/if}
      <button type="button" class="chip" onclick={app.timer.reset}>Sıfırla</button>
    </div>
  {/if}
</section>

<style>
  .module {
    display: flex;
    flex-direction: column;
    gap: 6px;
    padding: 8px 10px;
    border-left: 3px solid transparent;
  }
  .module.done {
    border-left-color: var(--accent);
    background: color-mix(in srgb, var(--accent) 12%, transparent);
  }
  .row,
  .presets {
    display: flex;
    flex-wrap: wrap;
    align-items: center;
    gap: 6px;
  }
  .label,
  .muted {
    color: var(--muted);
    font-size: 12px;
    letter-spacing: var(--label-spacing);
  }
  .time {
    font-family: var(--font-num);
    font-size: 26px;
    line-height: 1;
  }
  .compact .time {
    font-size: 20px;
  }
  .chip {
    padding: 3px 9px;
    border: 1px solid color-mix(in srgb, var(--text) 20%, transparent);
    border-radius: 999px;
    background: transparent;
    color: var(--text);
    font: inherit;
    font-size: 13px;
    cursor: pointer;
  }
  .chip:hover {
    border-color: var(--accent);
    color: var(--accent);
  }
  .tag {
    padding: 0 6px;
    border-radius: 4px;
    background: color-mix(in srgb, var(--accent) 25%, transparent);
    color: var(--accent);
    font-size: 12px;
    font-weight: 600;
  }
</style>
