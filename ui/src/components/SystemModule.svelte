<script lang="ts">
  import { isCompact, type ModuleSize } from '../lib/profiles/profiles'
  import type { AppState } from '../lib/state/app.svelte'
  import { formatUptime, ramPct, sparkPath } from '../lib/system/system'

  // Sistem (spec 7): seritte CPU / GPU sicakligi / RAM tek satir; tamda sayilar, son 5 dk grafikleri (normal mod),
  // acik kalma suresi ve esik asilinca en cok kullanan 3 islem. Esik asimi renk + "▲" ile (yalniz renk degil).
  let { app, size, layout }: { app: AppState; size: ModuleSize; layout: 'strip' | 'full' } = $props()

  const sys = $derived(app.state.system)
  const t = $derived(app.state.settings.systemThresholds)
  const ram = $derived(sys ? ramPct(sys.ramUsedMb, sys.ramTotalMb) : 0)
  const gpuHot = $derived(sys?.gpu?.tempC != null && sys.gpu.tempC >= t.gpuTempC)
  const ramHigh = $derived(sys !== null && ram >= t.ramPct)
  const cpuHigh = $derived(app.state.cpuHigh)
  const compact = $derived(isCompact(layout, size))
  const showGraphs = $derived(!compact && app.state.perfMode === 'normal')
  const gb = (mb: number) => (mb / 1024).toFixed(1)
</script>

<!-- Karta tiklaninca Gorev Yoneticisi (Faz 4). -->
<section
  class="module"
  class:compact
  class:large={size === 'l' && layout === 'full'}
  role="button"
  tabindex="0"
  title="Görev Yöneticisi'ni aç"
  onclick={app.openTaskManager}
  onkeydown={(e) => (e.key === 'Enter' || e.key === ' ') && (e.preventDefault(), app.openTaskManager())}
>
  {#if !sys}
    <p class="muted">Sistem verisi bekleniyor</p>
  {:else}
    <div class="stats">
      <div class="stat" class:warn={cpuHigh}>
        <span class="label">CPU</span>
        <span class="value num">{sys.cpu === null ? '–' : `${Math.round(sys.cpu)}%`}{#if cpuHigh}<span> ▲</span>{/if}</span>
        {#if showGraphs}<svg class="spark" viewBox="0 0 100 24" preserveAspectRatio="none" aria-hidden="true"><path d={sparkPath(app.state.history.cpu, 100, 24)} /></svg>{/if}
      </div>
      {#if sys.gpu}
        {@const wide = compact && layout === 'full'}
        <div class="stat" class:warn={gpuHot}>
          <span class="label">GPU</span>
          <span class="value num">
            {#if compact && !wide}{sys.gpu.tempC === null ? `${Math.round(sys.gpu.load)}%` : `${Math.round(sys.gpu.tempC)}°C`}{:else}{Math.round(sys.gpu.load)}%{#if sys.gpu.tempC !== null}<span class="sub"> · {Math.round(sys.gpu.tempC)}°C</span>{/if}{/if}{#if gpuHot}<span> ▲</span>{/if}
          </span>
          {#if (!compact || wide) && sys.gpu.vramTotalMb > 0}<span class="sub num">VRAM {gb(sys.gpu.vramUsedMb)} / {gb(sys.gpu.vramTotalMb)} GB</span>{/if}
          {#if showGraphs}<svg class="spark" viewBox="0 0 100 24" preserveAspectRatio="none" aria-hidden="true"><path d={sparkPath(app.state.history.gpu, 100, 24)} /></svg>{/if}
        </div>
      {/if}
      <div class="stat" class:warn={ramHigh}>
        <span class="label">RAM</span>
        <span class="value num">{ram}%{#if ramHigh}<span> ▲</span>{/if}</span>
        {#if !compact || layout === 'full'}<span class="sub num">{gb(sys.ramUsedMb)} / {gb(sys.ramTotalMb)} GB</span>{/if}
        {#if showGraphs}<svg class="spark" viewBox="0 0 100 24" preserveAspectRatio="none" aria-hidden="true"><path d={sparkPath(app.state.history.ram, 100, 24)} /></svg>{/if}
      </div>
    </div>
    {#if !compact}
      <p class="muted num">Açık: {formatUptime(sys.uptimeSec)}</p>
    {/if}
    {#if !compact && sys.top && sys.top.length > 0}
      <ol class="top">
        {#each sys.top as p (p.name)}
          <li><span class="name">{p.name}</span><span class="num">{Math.round(p.cpu)}%</span></li>
        {/each}
      </ol>
    {/if}
  {/if}
</section>

<style>
  .module {
    cursor: pointer;
    display: flex;
    flex-direction: column;
    gap: 6px;
    padding: 8px 10px;
  }
  .stats {
    display: grid;
    grid-template-columns: repeat(auto-fit, minmax(80px, 1fr));
    gap: 8px;
  }
  .compact .stats {
    display: flex;
    flex-wrap: wrap;
    gap: 4px 18px;
  }
  .stat {
    display: flex;
    flex-direction: column;
    gap: 2px;
    min-width: 0;
  }
  .compact .stat {
    flex-direction: row;
    align-items: baseline;
    gap: 6px;
  }
  .label {
    color: var(--muted);
    font-size: 11px;
    letter-spacing: var(--label-spacing);
  }
  .value {
    font-size: 18px;
    font-family: var(--font-num);
    font-weight: var(--weight-num);
  }
  .compact .value {
    font-size: 15px;
  }
  .sub {
    color: var(--muted);
    font-size: 12px;
  }
  .large .value {
    font-size: 28px;
  }
  .warn .value {
    color: var(--warn);
  }
  .spark {
    width: 100%;
    height: 24px;
  }
  .large .spark {
    height: 56px;
  }
  .spark path {
    fill: none;
    stroke: var(--accent);
    stroke-width: 1.5;
    vector-effect: non-scaling-stroke;
  }
  .warn .spark path {
    stroke: var(--warn);
  }
  .muted {
    margin: 0;
    color: var(--muted);
    font-size: 13px;
  }
  .top {
    margin: 0;
    padding: 6px 0 0;
    list-style: none;
    border-top: 1px solid color-mix(in srgb, var(--text) 10%, transparent);
  }
  .top li {
    display: flex;
    justify-content: space-between;
    gap: 8px;
    font-size: 13px;
  }
  .top .name {
    overflow: hidden;
    text-overflow: ellipsis;
    white-space: nowrap;
  }
</style>
