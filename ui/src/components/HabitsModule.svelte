<script lang="ts">
  import { autoFocus } from '../lib/actions/autoFocus'
  import { keyboardFocus } from '../lib/actions/keyboard'
  import { dayKey, longDay } from '../lib/calendar/days'
  import { heatmap, lastWeek, longestStreak, MAX_HABIT_NAME, MAX_HABITS, streak, WEEKS } from '../lib/habits/habits'
  import { isCompact, type ModuleSize } from '../lib/profiles/profiles'
  import type { AppState } from '../lib/state/app.svelte'

  // Gunluk takip ("zinciri kirma"): satir basina bir aliskanlik, son 7 gun ve seri. Ada tiklayinca GitHub tarzi
  // grafik acilir; ust satirdaki sayac hepsinin ortak grafigini acar.
  let { app, size, layout }: { app: AppState; size: ModuleSize; layout: 'strip' | 'full' } = $props()

  const ALL = 'hepsi'
  const today = $derived(dayKey(app.state.now))
  const items = $derived(app.state.habits.items)
  const days = $derived(isCompact(layout, size) ? [today] : lastWeek(today))
  const doneToday = $derived(items.filter((h) => h.days.includes(today)).length)

  let open = $state<string | null>(null)
  let adding = $state(false)
  let draft = $state('')
  let removing = $state(false)

  // L'de ortak grafik hep acik; ada tiklayinca o aliskanliginkine doner.
  const view = $derived(open ?? (size === 'l' ? ALL : null))
  const shown = $derived(view === ALL ? items : items.filter((h) => h.id === view))
  const single = $derived(view !== null && view !== ALL ? (shown[0] ?? null) : null)
  const grid = $derived(shown.length > 0 ? heatmap(shown, today, layout === 'full' ? WEEKS : 18) : [])

  function show(id: string) {
    open = open === id ? null : id
    removing = false
  }

  function submit() {
    if (draft.trim()) app.habits.add(draft)
    draft = ''
    adding = false
  }

  function remove(id: string) {
    if (!removing) {
      removing = true
      return
    }
    app.habits.remove(id)
    open = null
    removing = false
  }
</script>

<section class="module" class:large={size === 'l' && layout === 'full'}>
  <header>
    <span class="label">Günlük takip</span>
    {#if items.length > 0}
      <button type="button" class="total num" aria-expanded={view === ALL} title="Hepsinin grafiği" onclick={() => show(ALL)}>Bugün {doneToday}/{items.length}</button>
    {/if}
    {#if items.length < MAX_HABITS}
      <button type="button" class="add" aria-label="Alışkanlık ekle" title="Alışkanlık ekle" onclick={() => ((adding = true), (draft = ''))}>+</button>
    {/if}
  </header>

  {#if adding}
    <input
      class="input"
      type="text"
      maxlength={MAX_HABIT_NAME}
      placeholder="Her gün ne yapacaksın? Yaz, Enter"
      aria-label="Yeni alışkanlık"
      use:autoFocus
      use:keyboardFocus={app.keyboard}
      bind:value={draft}
      onkeydown={(e) => {
        if (e.key === 'Enter') submit()
        else if (e.key === 'Escape') {
          draft = ''
          adding = false
        }
      }}
      onblur={submit}
    />
  {/if}

  {#if items.length === 0 && !adding}
    <p class="empty">Her gün yapmak istediğin bir şey ekle, zinciri kırma.</p>
  {/if}

  {#if items.length > 0}
    <ul class:pack={size === 's'}>
      {#each items as h (h.id)}
        {@const n = streak(h.days, today)}
        <li style:--c="var(--{h.color})">
          <button type="button" class="name" aria-expanded={view === h.id} title="{h.name}: grafiği aç" onclick={() => show(h.id)}>{h.name}</button>
          <span class="streak num" class:alive={n > 0} title="Üst üste gün">{n > 0 ? `🔥 ${n}` : '–'}</span>
          <span class="days">
            {#each days as d (d)}
              {@const on = h.days.includes(d)}
              <button
                type="button"
                class="day"
                class:on
                class:today={d === today}
                aria-pressed={on}
                aria-label="{h.name}, {longDay(d)}"
                title={longDay(d)}
                onclick={() => app.habits.toggle(h.id, d)}>{on ? '✓' : ''}</button
              >
            {/each}
          </span>
        </li>
      {/each}
    </ul>
  {/if}

  {#if grid.length > 0}
    <div class="detail" style:--c={single ? `var(--${single.color})` : 'var(--ok)'}>
      <div
        class="map"
        role="img"
        aria-label="{single ? single.name : 'Bütün alışkanlıklar'}: son {grid.length} hafta"
        style:grid-template-columns="repeat({grid.length}, minmax(0, 1fr))"
      >
        {#each grid as week, w (w)}
          <div class="week">
            {#each week as cell, i (i)}
              <span
                class="cell"
                class:blank={!cell}
                style:--l={cell?.level ?? 0}
                title={cell ? `${longDay(cell.day)}${single ? (cell.count ? ': yapıldı' : '') : `: ${cell.count}/${items.length}`}` : undefined}
              ></span>
            {/each}
          </div>
        {/each}
      </div>
      {#if single}
        <p class="stats">
          <span>En uzun seri <b class="num">{longestStreak(single.days)}</b></span>
          <span>Toplam <b class="num">{single.days.length}</b> gün</span>
          <button type="button" class="remove" class:sure={removing} onclick={() => remove(single.id)}>{removing ? 'Geçmişiyle silinsin mi?' : 'Sil'}</button>
        </p>
      {/if}
    </div>
  {/if}
</section>

<style>
  .module {
    display: flex;
    flex-direction: column;
    gap: 6px;
    padding: 8px 10px;
  }
  header {
    display: flex;
    align-items: center;
    gap: 8px;
  }
  .label {
    flex: 1;
    color: var(--muted);
    font-size: 12px;
    letter-spacing: var(--label-spacing);
  }
  button {
    border: 0;
    background: transparent;
    color: inherit;
    font: inherit;
    text-shadow: inherit;
    cursor: pointer;
  }
  .total {
    padding: 0;
    color: var(--muted);
    font-size: 12px;
  }
  .add {
    padding: 0 6px;
    color: var(--muted);
  }
  .total:hover,
  .add:hover {
    color: var(--accent);
  }
  .empty {
    margin: 0;
    color: var(--muted);
    font-size: 13px;
  }
  ul {
    display: flex;
    flex-direction: column;
    gap: 4px;
    margin: 0;
    padding: 0;
    list-style: none;
  }
  /* S: genis kartta yan yana, bos yer kalmasin. */
  .pack {
    display: grid;
    grid-template-columns: repeat(auto-fill, minmax(min(240px, 100%), 1fr));
    column-gap: 24px;
  }
  li {
    display: flex;
    align-items: center;
    gap: 8px;
  }
  .name {
    flex: 1;
    min-width: 0;
    overflow: hidden;
    padding: 2px 0;
    text-align: left;
    text-overflow: ellipsis;
    white-space: nowrap;
  }
  .name[aria-expanded='true'] {
    font-weight: 700;
  }
  .streak {
    min-width: 42px;
    color: var(--muted);
    font-size: 12px;
    text-align: right;
    white-space: nowrap;
  }
  .streak.alive {
    color: var(--text);
  }
  .days {
    display: flex;
    gap: 4px;
  }
  .day {
    width: 20px;
    height: 20px;
    padding: 0;
    border: 1px solid color-mix(in srgb, var(--text) 25%, transparent);
    border-radius: 6px;
    font-size: 12px;
    line-height: 1;
  }
  .large .day {
    width: 28px;
    height: 28px;
    font-size: 15px;
  }
  .day.today {
    border-color: var(--c);
  }
  .day.on {
    border-color: transparent;
    background: var(--c);
    color: #101318;
    text-shadow: none;
  }
  .detail {
    display: flex;
    flex-direction: column;
    gap: 6px;
  }
  .map {
    display: grid;
    gap: 2px;
    max-width: 520px;
  }
  .large .map {
    max-width: none;
  }
  .week {
    display: flex;
    flex-direction: column;
    gap: 2px;
  }
  .cell {
    aspect-ratio: 1;
    border-radius: 2px;
    background:
      linear-gradient(color-mix(in srgb, var(--c) calc(var(--l) * 25%), transparent) 0 0),
      color-mix(in srgb, var(--text) 10%, transparent);
  }
  .cell.blank {
    visibility: hidden;
  }
  .stats {
    display: flex;
    gap: 12px;
    margin: 0;
    color: var(--muted);
    font-size: 12px;
  }
  .stats b {
    color: var(--text);
  }
  .remove {
    margin-left: auto;
    padding: 0;
    color: var(--muted);
    font-size: 12px;
  }
  .remove:hover,
  .remove.sure {
    color: var(--important);
  }
  .input {
    box-sizing: border-box;
    width: 100%;
    padding: 4px 6px;
    border: 1px solid var(--accent);
    border-radius: 4px;
    background: var(--bg);
    color: var(--text);
    font: inherit;
    font-size: 13px;
  }
</style>
