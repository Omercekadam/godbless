<script lang="ts">
  import type { UsageWindow } from '../lib/bridge/types'
  import { isCompact, type ModuleSize } from '../lib/profiles/profiles'
  import type { AppState } from '../lib/state/app.svelte'
  import { leftText, pct, resetText, shownSources } from '../lib/usage/usage'

  // Kullanim limitleri: Claude (Faz 4) ve Antigravity (1.5). 5 saatlik ve haftalik pencerenin dolulugu ve sifirlanma
  // zamani. Claude: Claude Code'un durum satiri, o yoksa cekirdek 5 dk'da bir sorar. Antigravity: bu bilgisayardaki
  // yerel servisi. L'de ikisi yan yana gorunebilir; S'de karta dokununca digerine gecer.
  let { app, size, layout }: { app: AppState; size: ModuleSize; layout: 'strip' | 'full' } = $props()

  const WARN = 80
  const now = $derived(app.state.now)
  const s = $derived(app.state.settings)
  const large = $derived(size === 'l' && layout === 'full')
  const installed = $derived(app.state.antigravity?.installed ?? false)
  const shown = $derived(shownSources(s, installed, large))
  const both = $derived(shown.length > 1)

  type Group = { name: string; from: string; fiveHour: UsageWindow | null; sevenDay: UsageWindow | null }
  const claude = $derived(app.state.claudeUsage)
  const anti = $derived(app.state.antigravity)
  const groups = $derived<Group[]>([
    ...(shown.includes('claude') && claude && (claude.fiveHour || claude.sevenDay) ? [{ name: 'Claude', from: '', fiveHour: claude.fiveHour, sevenDay: claude.sevenDay }] : []),
    ...(shown.includes('antigravity') ? (anti?.groups ?? []).map((g) => ({ ...g, from: 'Antigravity' })) : []),
  ])
  const busiest = $derived(groups.toSorted((a, b) => top(b) - top(a))[0])
  const top = (g: Group) => Math.max(pct(g.fiveHour, now), pct(g.sevenDay, now))
  const windows = (g: Group) => [
    { label: '5 saat', short: '5 sa', w: g.fiveHour, week: false },
    { label: 'Hafta', short: 'hafta', w: g.sevenDay, week: true },
  ]

  const messages = $derived(
    [
      shown.includes('claude') &&
        (claude?.error === 'login'
          ? 'Claude girişi otomatik yenilenemedi: terminalde bir kez claude çalıştırın.'
          : claude?.error === 'network'
            ? 'Claude kullanımı şu an alınamıyor.'
            : !claude || (!claude.fiveHour && !claude.sevenDay)
              ? 'Claude kullanımı: bir Claude Code oturumu cevap verince görünür.'
              : age(claude.receivedAt, both ? 'Claude: son' : 'Son')),
      shown.includes('antigravity') &&
        (anti?.error === 'format'
          ? 'Antigravity kullanımı alınamıyor.'
          : !anti || anti.groups.length === 0
            ? 'Antigravity açılınca kullanımı görünür.'
            : anti.error === 'closed'
              ? `Antigravity kapalı. ${age(anti.receivedAt, 'Son', 0)}`
              : age(anti.receivedAt, both ? 'Antigravity: son' : 'Son')),
    ].filter((m): m is string => !!m),
  )
  function age(at: number, label: string, from = 30): string {
    const min = Math.floor((now - at) / 60_000)
    if (min < from) return ''
    return `${label} güncelleme ${min < 120 ? `${min} dk` : `${Math.floor(min / 60)} sa`} önce`
  }

  function choose(source: 'claude' | 'antigravity' | 'both') {
    app.updateSettings(source === 'both' ? { usageBoth: true } : large ? { usageBoth: false, usageSource: source } : { usageSource: source })
  }
</script>

{#snippet value(w: UsageWindow | null)}
  <span class="num value" class:warn={pct(w, now) >= WARN}>%{pct(w, now)}{#if pct(w, now) >= WARN}<span class="up">▲</span>{/if}</span>
{/snippet}

{#snippet bar(g: Group, label: string, w: UsageWindow | null)}
  <span class="bar" class:warn={pct(w, now) >= WARN} role="meter" aria-label="{g.name} {label} kullanımı" aria-valuenow={pct(w, now)} aria-valuemin={0} aria-valuemax={100}>
    <span class="fill" style:width="{pct(w, now)}%"></span>
  </span>
{/snippet}

<section class="module" class:large>
  {#if isCompact(layout, size)}
    {#snippet line()}
      {#if busiest}
        <span class="label">{busiest.name}</span>
        {#each windows(busiest) as r (r.label)}
          {#if r.w}<span class="num" class:warn={pct(r.w, now) >= WARN}>{r.short} %{pct(r.w, now)}{#if pct(r.w, now) >= WARN}<span class="up">▲</span>{/if}</span>{#if layout === 'full'}<span class="muted">{resetText(r.w, r.week, now)}</span>{/if}{/if}
        {/each}
      {:else}
        <span class="muted">{messages[0]}</span>
      {/if}
    {/snippet}
    {#if installed}
      <button type="button" class="line" title="{s.usageSource === 'claude' ? 'Antigravity' : 'Claude'} kullanımını göster" onclick={() => choose(s.usageSource === 'claude' ? 'antigravity' : 'claude')}>{@render line()}</button>
    {:else}
      <div class="line">{@render line()}</div>
    {/if}
  {:else}
    <header>
      <span class="label">{installed ? 'Kullanım' : 'Claude kullanımı'}</span>
      {#if installed}
        <div class="switch" role="group" aria-label="Hangi kullanım">
          <button type="button" aria-pressed={!both && s.usageSource === 'claude'} onclick={() => choose('claude')}>Claude</button>
          <button type="button" aria-pressed={!both && s.usageSource === 'antigravity'} onclick={() => choose('antigravity')}>Antigravity</button>
          {#if large}<button type="button" aria-pressed={both} onclick={() => choose('both')}>İkisi</button>{/if}
        </div>
      {/if}
    </header>
    {#if both && groups.length > 0}
      <div class="table">
        <div class="tr head"><span></span><span class="muted">5 saat</span><span class="muted">Hafta</span></div>
        {#each groups as g (g.from + g.name)}
          <div class="tr">
            <span class="who"><strong>{g.name}</strong>{#if g.from}<span class="muted">{g.from}</span>{/if}</span>
            {#each windows(g) as r (r.label)}
              <span class="cell">
                {#if r.w}{@render value(r.w)}<span class="muted when">{resetText(r.w, r.week, now).replace(' sıfırlanır', '')}</span>{@render bar(g, r.label, r.w)}{/if}
              </span>
            {/each}
          </div>
        {/each}
      </div>
    {:else}
      {#each groups as g (g.from + g.name)}
        {#if g.from}<strong class="group">{g.name}</strong>{/if}
        {#each windows(g) as r (r.label)}
          {#if r.w}
            <div class="row">
              <span class="name">{r.label}</span>
              {@render bar(g, r.label, r.w)}
              {@render value(r.w)}
              <span class="muted reset">{[resetText(r.w, r.week, now), g.from && leftText(r.w, now)].filter(Boolean).join(', ')}</span>
            </div>
          {/if}
        {/each}
      {/each}
    {/if}
    {#each messages as m (m)}<p class="muted">{m}</p>{/each}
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
  header {
    display: flex;
    align-items: center;
    justify-content: space-between;
    gap: 8px;
  }
  .switch {
    display: flex;
    padding: 2px;
    border-radius: calc(var(--radius) * 0.7);
    background: color-mix(in srgb, var(--text) 12%, transparent);
  }
  .switch button {
    padding: 3px 10px;
    border: 0;
    border-radius: calc(var(--radius) * 0.55);
    background: transparent;
    color: var(--text);
    font: inherit;
    font-size: 12px;
    font-weight: 550;
    text-shadow: inherit;
    cursor: pointer;
  }
  .switch button[aria-pressed='true'] {
    background: var(--text);
    color: var(--bg);
    text-shadow: none;
  }
  .line {
    display: flex;
    align-items: baseline;
    gap: 10px;
    padding: 0;
    border: 0;
    background: none;
    color: inherit;
    font: inherit;
    font-size: 14px;
    text-align: left;
    text-shadow: inherit;
  }
  button.line {
    cursor: pointer;
  }
  .group {
    margin-top: 2px;
    font-size: 13px;
    font-weight: 600;
  }
  .row {
    display: grid;
    grid-template-columns: 52px 1fr 52px;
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
  .bar.warn .fill {
    background: var(--warn);
  }
  .value {
    text-align: right;
    font-family: var(--font-num);
    font-weight: var(--weight-num);
  }
  .up {
    margin-left: 4px;
  }
  .num.warn {
    color: var(--warn);
  }
  .reset {
    grid-column: 2 / 4;
    font-size: 11px;
  }
  .large .row {
    grid-template-columns: 64px 1fr 72px;
  }
  .large .name,
  .large .group {
    font-size: 16px;
  }
  .large .row .bar {
    height: 16px;
    border-radius: 8px;
  }
  .large .value {
    font-size: 20px;
  }
  .large .reset {
    font-size: 13px;
  }
  .table {
    display: flex;
    flex-direction: column;
  }
  .tr {
    display: grid;
    grid-template-columns: minmax(84px, 0.8fr) 1fr 1fr;
    column-gap: 16px;
    align-items: center;
    padding: 9px 0;
    border-top: 1px solid color-mix(in srgb, var(--text) 14%, transparent);
  }
  .tr.head {
    padding: 0 0 4px;
    border-top: 0;
  }
  .who {
    display: flex;
    flex-direction: column;
    min-width: 0;
    font-size: 14px;
  }
  .who strong {
    font-weight: 600;
  }
  .cell {
    display: grid;
    grid-template-columns: auto 1fr;
    align-items: baseline;
    row-gap: 4px;
  }
  .cell .when {
    text-align: right;
    white-space: nowrap;
  }
  .cell .bar {
    grid-column: 1 / 3;
  }
  .muted {
    margin: 0;
    color: var(--muted);
    font-size: 12px;
  }
</style>
