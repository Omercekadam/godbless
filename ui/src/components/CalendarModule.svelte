<script lang="ts">
  import { autoFocus } from '../lib/actions/autoFocus'
  import { keyboardFocus } from '../lib/actions/keyboard'
  import { addDays, addMonths, dayKey, longDay, monthGrid, shortDay, toDate, weekdayIndex, type DayKey } from '../lib/calendar/days'
  import { CARD_DRAG, dueOn, MAX_TEXT, upcoming } from '../lib/cards/cards'
  import type { ModuleSize } from '../lib/profiles/profiles'
  import type { AppState } from '../lib/state/app.svelte'

  // Takvim: ay gorunumu + tarihli gorevler. Gorevler panosuyla ayni kartlar; gunu gelen gorev kendiliginden Bugun'e
  // gecer. Panodan bir karti bir gunun ustune birakmak ona tarih verir. Seritte gorunmez.
  let { app, size, layout }: { app: AppState; size: ModuleSize; layout: 'strip' | 'full' } = $props()

  const today = $derived(dayKey(app.state.now))
  const title = new Intl.DateTimeFormat('tr-TR', { month: 'long', year: 'numeric' })

  // Gosterilen donemin bir gunu; null: bugun (ay ve hafta kendiliginden ilerler). S tek hafta, M ve L ay gosterir.
  let anchor = $state<DayKey | null>(null)
  let selected = $state<DayKey | null>(null)
  let adding = $state(false)
  let draft = $state('')
  let over = $state<DayKey | null>(null)

  const week = $derived(size === 's')
  const shown = $derived(anchor ?? today)
  const month = $derived(shown.slice(0, 7))
  const days = $derived(week ? Array.from({ length: 7 }, (_, i) => addDays(shown, i - weekdayIndex(shown))) : monthGrid(month))
  const next = $derived(size === 'l' ? upcoming(app.state.cards, today).slice(0, 6) : [])
  const go = (step: number) => (anchor = week ? addDays(shown, step * 7) : `${addMonths(month, step)}-01`)
  const list = $derived(selected ? dueOn(app.state.cards, selected) : [])

  function select(d: DayKey) {
    selected = selected === d ? null : d
    adding = false
  }

  function submit() {
    if (selected && draft.trim()) app.cards.addDated(draft, selected)
    draft = ''
    adding = false
  }

  function drop(e: DragEvent, d: DayKey) {
    over = null
    const id = e.dataTransfer?.getData(CARD_DRAG)
    if (!id) return
    e.preventDefault()
    e.stopPropagation()
    app.cards.setDue(id, d)
    selected = d
  }
</script>

{#if layout === 'full'}
  <section class="module" data-size={size}>
    <header>
      <button type="button" class="title" title="Bugüne dön" onclick={() => (anchor = null)}>{title.format(toDate(`${month}-01`))}</button>
      <button type="button" class="nav" aria-label={week ? 'Önceki hafta' : 'Önceki ay'} onclick={() => go(-1)}>‹</button>
      <button type="button" class="nav" aria-label={week ? 'Sonraki hafta' : 'Sonraki ay'} onclick={() => go(1)}>›</button>
    </header>
    <div class="grid">
      {#each ['Pt', 'Sa', 'Ça', 'Pe', 'Cu', 'Ct', 'Pz'] as name (name)}<span class="head">{name}</span>{/each}
      {#each days as d (d)}
        {@const tasks = dueOn(app.state.cards, d)}
        {@const waiting = tasks.filter((t) => t.column !== 'done').length}
        <button
          type="button"
          class="day num"
          class:other={d.slice(0, 7) !== month}
          class:today={d === today}
          class:selected={d === selected}
          class:over={d === over}
          aria-label="{longDay(d)}{tasks.length ? `, ${tasks.length} görev` : ''}"
          aria-pressed={d === selected}
          onclick={() => select(d)}
          ondragover={(e) => {
            if (!e.dataTransfer?.types.includes(CARD_DRAG)) return
            e.preventDefault()
            over = d
          }}
          ondragleave={() => (over = null)}
          ondrop={(e) => drop(e, d)}
        >
          {Number(d.slice(8))}
          {#if tasks.length > 0}<span class="dot" class:late={waiting > 0 && d < today} class:finished={waiting === 0} aria-hidden="true"></span>{/if}
        </button>
      {/each}
    </div>
    {#if selected}
      <div class="agenda">
        <header>
          <span class="label">{longDay(selected)}</span>
          <button type="button" class="nav" aria-label="Bu güne görev ekle" title="Görev ekle" onclick={() => ((adding = true), (draft = ''))}>+</button>
        </header>
        {#if adding}
          <input
            class="input"
            type="text"
            maxlength={MAX_TEXT}
            placeholder="Görev yaz, Enter"
            aria-label="Yeni tarihli görev"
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
        {#each list as c (c.id)}
          <div class="task" class:done={c.column === 'done'}>
            <button
              type="button"
              class="check"
              aria-pressed={c.column === 'done'}
              aria-label="{c.text}: bitti"
              onclick={() => app.cards.move(c.id, c.column === 'done' ? (selected! > today ? 'next' : 'today') : 'done')}>{c.column === 'done' ? '✓' : ''}</button
            >
            <span class="text">{c.text}</span>
            <button type="button" class="nav" title="Tarihi kaldır" aria-label="{c.text}: tarihi kaldır" onclick={() => app.cards.setDue(c.id, null)}>×</button>
          </div>
        {:else}
          {#if !adding}<p class="empty">Görev yok.</p>{/if}
        {/each}
      </div>
    {:else if next.length > 0}
      <div class="agenda">
        <span class="label">Yaklaşan</span>
        {#each next as c (c.id)}
          <button type="button" class="soon" onclick={() => select(c.due!)}><span class="text">{c.text}</span><span class="when">{c.due === today ? 'bugün' : shortDay(c.due!)}</span></button>
        {/each}
      </div>
    {/if}
  </section>
{/if}

<style>
  .module,
  .agenda {
    display: flex;
    flex-direction: column;
    gap: 6px;
  }
  .module {
    padding: 8px 10px;
  }
  .agenda {
    max-height: 160px;
    overflow-y: auto;
  }
  header {
    display: flex;
    align-items: center;
    gap: 4px;
  }
  button {
    border: 0;
    background: transparent;
    color: inherit;
    font: inherit;
    text-shadow: inherit;
    cursor: pointer;
  }
  .title {
    flex: 1;
    padding: 0;
    font-weight: 700;
    text-align: left;
  }
  .label {
    flex: 1;
    color: var(--muted);
    font-size: 12px;
  }
  .nav {
    padding: 0 6px;
    color: var(--muted);
  }
  .nav:hover {
    color: var(--accent);
  }
  .grid {
    display: grid;
    grid-template-columns: repeat(7, minmax(0, 1fr));
    gap: 2px;
  }
  .head {
    color: var(--muted);
    font-size: 11px;
    text-align: center;
  }
  .day {
    position: relative;
    height: 26px;
    padding: 0;
    border: 1px solid transparent;
    border-radius: 7px;
    font-size: 12px;
  }
  [data-size='l'] .day {
    height: 40px;
    font-size: 15px;
  }
  .soon {
    display: flex;
    gap: 8px;
    padding: 0;
    font-size: 13px;
    text-align: left;
  }
  .when {
    color: var(--accent);
    font-size: 12px;
  }
  .day:hover,
  .day.over {
    border-color: var(--accent);
  }
  .day.other {
    opacity: 0.4;
  }
  .day.today {
    background: var(--accent);
    color: #101318;
    font-weight: 700;
    text-shadow: none;
  }
  .day.selected {
    border-color: var(--text);
  }
  .dot {
    position: absolute;
    bottom: 2px;
    left: 50%;
    width: 5px;
    height: 5px;
    margin-left: -2.5px;
    border-radius: 50%;
    background: var(--warn);
  }
  .dot.late {
    background: var(--important);
  }
  .dot.finished {
    background: var(--ok);
  }
  .task {
    display: flex;
    align-items: center;
    gap: 8px;
    font-size: 13px;
  }
  .check {
    flex: none;
    width: 18px;
    height: 18px;
    padding: 0;
    border: 1px solid color-mix(in srgb, var(--text) 35%, transparent);
    border-radius: 5px;
    font-size: 11px;
    line-height: 1;
  }
  .text {
    flex: 1;
    min-width: 0;
    overflow-wrap: anywhere;
  }
  .done .text {
    color: var(--muted);
    text-decoration: line-through;
  }
  .empty {
    margin: 0;
    color: var(--muted);
    font-size: 12px;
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
