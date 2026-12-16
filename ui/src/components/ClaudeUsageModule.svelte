<script lang="ts">
  import type { UsageWindow } from '../lib/bridge/types'
  import { isCompact, type ModuleSize } from '../lib/profiles/profiles'
  import type { AppState } from '../lib/state/app.svelte'

  // Claude kullanim limiti (Faz 4): 5 saatlik ve haftalik pencerenin dolulugu ve sifirlanma zamani.
  // Kaynak: Claude Code'un durum satiri (godbless usage); o yoksa cekirdek Claude Code girisiyle 5 dk'da bir sorar.
  let { app, size, layout }: { app: AppState; size: ModuleSize; layout: 'strip' | 'full' } = $props()

  const u = $derived(app.state.claudeUsage)
  const now = $derived(app.state.now)
  const hm = new Intl.DateTimeFormat('tr-TR', { hour: '2-digit', minute: '2-digit' })
  const dayHm = new Intl.DateTimeFormat('tr-TR', { weekday: 'short', hour: '2-digit', minute: '2-digit' })
  const WARN = 80

  type Row = { label: string; short: string; w: UsageWindow | null; week: boolean }
  const rows = $derived<Row[]>([
    { label: '5 saat', short: '5 sa', w: u?.fiveHour ?? null, week: false },
    { label: 'Hafta', short: 'hafta', w: u?.sevenDay ?? null, week: true },
  ])
  const ageMin = $derived(u ? Math.floor((now - u.receivedAt) / 60_000) : 0)
  const hasData = $derived(!!u && (u.fiveHour !== null || u.sevenDay !== null))
  const errorText = $derived(
    u?.error === 'login'
      ? 'Claude girişi otomatik yenilenemedi: terminalde bir kez claude çalıştırın.'
      : u?.error === 'network'
        ? 'Kullanım bilgisi şu an alınamıyor.'
        : '',
  )

  const reset = (w: UsageWindow | null) => (w?.resetsAt ? w.resetsAt * 1000 : null)
  const expired = (w: UsageWindow | null) => (reset(w) ?? Infinity) <= now
  const pct = (w: UsageWindow | null) => (w === null || expired(w) ? 0 : Math.round(w.usedPercentage))
  function resetText(r: Row): string {
    const at = reset(r.w)
    if (at === null) return ''
    if (at <= now) return 'sıfırlandı'
    return `${(r.week ? dayHm : hm).format(at)} sıfırlanır`
  }
</script>

<section class="module" class:large={size === 'l' && layout === 'full'}>
  {#if !hasData}
    <p class="muted">{errorText || 'Claude kullanımı: bir Claude Code oturumu cevap verince görünür.'}</p>
  {:else if isCompact(layout, size)}
    <div class="line">
      <span class="label">Claude</span>
      {#each rows as r (r.label)}
        {#if r.w}<span class="num" class:warn={pct(r.w) >= WARN}>{r.short} %{pct(r.w)}{#if pct(r.w) >= WARN}<span> ▲</span>{/if}</span>{#if layout === 'full'}<span class="muted">{resetText(r)}</span>{/if}{/if}
      {/each}
    </div>
  {:else}
    <span class="label">Claude kullanımı</span>
    {#each rows as r (r.label)}
      {#if r.w}
        <div class="row" class:warn={pct(r.w) >= WARN}>
          <span class="name">{r.label}</span>
          <span class="bar" role="meter" aria-label="{r.label} kullanımı" aria-valuenow={pct(r.w)} aria-valuemin={0} aria-valuemax={100}>
            <span class="fill" style:width="{pct(r.w)}%"></span>
          </span>
          <span class="num value">%{pct(r.w)}{#if pct(r.w) >= WARN}<span> ▲</span>{/if}</span>
          <span class="muted reset">{resetText(r)}</span>
        </div>
      {/if}
    {/each}
    {#if errorText}<p class="muted">{errorText}</p>{/if}
    {#if ageMin >= 30}<p class="muted">Son güncelleme {ageMin} dk önce</p>{/if}
  {/if}
</section>

<style>
  .module {
    display: flex;
    flex-direction: column;
    gap: 6px;
    padding: 8px 10px;
  }
  .label {
    color: var(--muted);
    font-size: 12px;
    letter-spacing: var(--label-spacing);
  }
  .line {
    display: flex;
    align-items: baseline;
    gap: 10px;
    font-size: 14px;
  }
  .row {
    display: grid;
    grid-template-columns: 52px 1fr 52px;
    grid-template-rows: auto auto;
    align-items: center;
    column-gap: 8px;
  }
  .name {
    font-size: 13px;
  }
  .bar {
    height: 8px;
    border-radius: 4px;
    background: color-mix(in srgb, var(--text) 10%, transparent);
    overflow: hidden;
  }
  .fill {
    display: block;
    height: 100%;
    background: var(--accent);
  }
  .large .row {
    grid-template-columns: 64px 1fr 72px;
  }
  .large .name {
    font-size: 16px;
  }
  .large .bar {
    height: 16px;
    border-radius: 8px;
  }
  .large .value {
    font-size: 20px;
  }
  .warn .fill {
    background: var(--warn);
  }
  .value {
    text-align: right;
    font-family: var(--font-num);
    font-weight: var(--weight-num);
  }
  .warn .value,
  .line .warn {
    color: var(--warn);
  }
  .reset {
    grid-column: 2 / 4;
    font-size: 11px;
  }
  .large .reset {
    font-size: 13px;
  }
  .muted {
    margin: 0;
    color: var(--muted);
    font-size: 12px;
  }
</style>
