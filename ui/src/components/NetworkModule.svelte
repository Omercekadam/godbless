<script lang="ts">
  import { isCompact, type ModuleSize } from '../lib/profiles/profiles'
  import type { AppState } from '../lib/state/app.svelte'
  import { formatBps, formatMs, netState } from '../lib/system/system'

  // Ag (spec 7): seritte ping; tamda modem ve internet ping'i, 5 dk ortalama/kayip, indirme/yukleme hizi.
  // "Internet yok" durumunda sorunun modemde mi disarida mi oldugu yazilir.
  let { app, size, layout }: { app: AppState; size: ModuleSize; layout: 'strip' | 'full' } = $props()

  const net = $derived(app.state.network)
  const status = $derived(netState(net?.gatewayMs ?? null, net?.internetMs ?? null, net !== null && (net.internetLoss > 0 || net.internetMs !== null || net.internetAvgMs !== null)))
  const compact = $derived(isCompact(layout, size))
  // Tam duzende S: hepsi tek satirda.
  const wide = $derived(compact && layout === 'full')
  const lossy = $derived(net !== null && net.internetLoss >= 5)
</script>

<section class="module" class:compact class:large={size === 'l' && layout === 'full'}>
  {#if !net}
    <p class="muted">Ağ verisi bekleniyor</p>
  {:else}
    <div class="row">
      <span class="label">Ping</span>
      {#if status === 'no-internet'}
        <span class="value warn">İnternet yok ▲</span><span class="sub">modem yanıt veriyor</span>
      {:else if status === 'no-gateway'}
        <span class="value warn">Bağlantı yok ▲</span><span class="sub">modeme ulaşılamıyor</span>
      {:else}
        <span class="value num" class:warn={lossy}>{formatMs(net.internetMs)}{#if lossy}<span> ▲</span>{/if}</span>
      {/if}
      {#if wide}
        <span class="cell num"><span class="label">Modem</span> {formatMs(net.gatewayMs)}</span>
        <span class="cell num" class:warn={lossy}><span class="label">Kayıp</span> %{net.internetLoss}</span>
        <span class="cell num"><span class="label">↓</span> {formatBps(net.downBps)}</span>
        <span class="cell num"><span class="label">↑</span> {formatBps(net.upBps)}</span>
      {/if}
    </div>
    {#if !compact}
      <dl class="grid num">
        <dt>Modem</dt>
        <dd>{formatMs(net.gatewayMs)}</dd>
        <dt>5 dk ort.</dt>
        <dd>{formatMs(net.internetAvgMs)}</dd>
        <dt>Kayıp</dt>
        <dd class:warn={lossy}>%{net.internetLoss}</dd>
        <dt>İndirme</dt>
        <dd>{formatBps(net.downBps)}</dd>
        <dt>Yükleme</dt>
        <dd>{formatBps(net.upBps)}</dd>
      </dl>
    {:else if !wide}
      <p class="sub num">↓ {formatBps(net.downBps)} · ↑ {formatBps(net.upBps)} · Kayıp %{net.internetLoss}</p>
    {/if}
  {/if}
</section>

<style>
  .module {
    display: flex;
    flex-direction: column;
    gap: 6px;
    padding: 8px 10px;
  }
  .row {
    display: flex;
    align-items: baseline;
    gap: 8px;
    flex-wrap: wrap;
  }
  .cell {
    margin-left: auto;
    font-size: 14px;
    white-space: nowrap;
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
  .large .value {
    font-size: 30px;
  }
  .warn {
    color: var(--warn);
  }
  .sub,
  .muted {
    margin: 0;
    color: var(--muted);
    font-size: 12px;
  }
  .grid {
    display: grid;
    grid-template-columns: auto 1fr;
    gap: 2px 10px;
    margin: 0;
    font-size: 13px;
  }
  .large .grid {
    gap: 6px 10px;
    font-size: 16px;
  }
  dt {
    color: var(--muted);
  }
  dd {
    margin: 0;
    text-align: right;
  }
</style>
