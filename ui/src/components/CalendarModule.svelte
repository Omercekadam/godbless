<script lang="ts">
  import { autoFocus } from '../lib/actions/autoFocus'
  import { keyboardFocus } from '../lib/actions/keyboard'
  import { addDays, addMonths, dayKey, longDay, monthGrid, shortDay, toDate, weekdayIndex, type DayKey } from '../lib/calendar/days'
  import { comingEvents, FEED_COLORS, groupByDay, nextEvents, timeOn } from '../lib/calendar/events'
  import { EVERY, EVERY_NAMES, nextOn, repeatsOn, type Every } from '../lib/calendar/repeats'
  import { searchCalendar } from '../lib/calendar/search'
  import { nextSpecials, specialsOn, specialsWithin, type Special } from '../lib/calendar/special'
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
  // null: tek seferlik gorev.
  let every = $state<Every | null>(null)
  let dropping = $state<string | null>(null)
  let searching = $state(false)
  let query = $state('')
  let over = $state<DayKey | null>(null)

  const week = $derived(size === 's')
  const shown = $derived(anchor ?? today)
  const month = $derived(shown.slice(0, 7))
  const days = $derived(week ? Array.from({ length: 7 }, (_, i) => addDays(shown, i - weekdayIndex(shown))) : monthGrid(month))
  const tomorrow = $derived(addDays(today, 1))
  const repeatById = $derived(new Map(app.state.repeats.items.map((r) => [r.id, r])))
  const special = $derived(app.state.settings.specialDays)
  const specialOf = (d: DayKey): Special[] => (special ? specialsOn(d) : [])
  // Yaklasanlar: tarihli gorevler + her tekrarin yarindan sonraki ilk gunu. S ve M'de yalnizca yarinkiler yazilir.
  const coming = $derived(
    [
      ...upcoming(app.state.cards, today).map((c) => ({ key: c.id, text: c.text, due: c.due! })),
      ...app.state.repeats.items.map((r) => ({ key: r.id, text: r.text, due: nextOn(r, tomorrow) })),
    ].sort((a, b) => a.due.localeCompare(b.due)),
  )
  // Bagli takvimler.
  const feeds = $derived(app.state.calendar.feeds)
  const colors = $derived(new Map(feeds.map((f) => [f.id, FEED_COLORS[f.color]])))
  const colorOf = (feed: string) => colors.get(feed) ?? FEED_COLORS[0]
  const byDay = $derived(groupByDay(app.calendar.events()))
  const eventsOf = (d: DayKey) => byDay.get(d) ?? []
  const clock = $derived(new Date(app.state.now).toTimeString().slice(0, 5))
  // Ozel gunler ve etkinlikler: S ve M'de bugun ve yarin, L'de iki hafta.
  const span = $derived(size === 'l' ? 14 : 2)
  type Row = { key: string; text: string; due: DayKey; time?: string; when?: string; color?: string }
  const near = $derived<Row[]>([
    ...(special ? specialsWithin(today, span).map((s) => ({ key: s.due + s.text, ...s })) : []),
    ...comingEvents(app.calendar.events(), colorOf, today, clock, span),
  ])
  const rowOrder = (r: Row) => r.due + (r.time ?? '')
  const next = $derived(
    [...near, ...(size === 'l' ? coming : coming.filter((c) => c.due === tomorrow))]
      .sort((a, b) => rowOrder(a).localeCompare(rowOrder(b)))
      .slice(0, { s: 3, m: 4, l: 8 }[size]),
  )
  const whenText = (d: DayKey) => (d === today ? 'bugün' : d === tomorrow ? 'yarın' : shortDay(d))
  const go = (step: number) => (anchor = week ? addDays(shown, step * 7) : `${addMonths(month, step)}-01`)
  const list = $derived(selected ? dueOn(app.state.cards, selected) : [])
  const repeating = $derived(selected ? repeatsOn(app.state.repeats, selected, today) : [])
  const hits = $derived(
    searching
      ? searchCalendar(query, today, [
          ...app.state.cards.items.filter((c) => c.due && !c.archived && !c.deletedAt).map((c) => ({ text: c.text, due: c.due! })),
          ...app.state.repeats.items.map((r) => ({ text: r.text, due: nextOn(r, tomorrow) })),
          ...(special ? nextSpecials(today) : []),
          ...nextEvents(app.calendar.events(), today),
        ])
      : [],
  )

  function select(d: DayKey) {
    selected = selected === d ? null : d
    adding = false
    dropping = null
  }
  function openDay(d: DayKey) {
    anchor = d
    selected = d
    adding = false
    closeSearch()
  }
  function closeSearch() {
    searching = false
    query = ''
  }
  // Iki tikla silinir: tekrar butun gelecek gunlerden kalkar.
  function dropRepeat(id: string) {
    if (dropping !== id) {
      dropping = id
      return
    }
    app.repeats.remove(id)
    dropping = null
  }

  function submit() {
    if (selected && draft.trim()) {
      if (every) app.repeats.add(draft, every, selected)
      else app.cards.addDated(draft, selected)
    }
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

{#snippet soon(r: Omit<Row, 'key'>)}
  <button type="button" class="soon" onclick={() => openDay(r.due)}>
    {#if r.color}<span class="bar" style:background={r.color} aria-hidden="true"></span>{/if}<span class="text">{r.text}</span><span class="when num">{r.when ?? whenText(r.due)}</span>
  </button>
{/snippet}

{#snippet repeatLabel(id: string)}
  <button type="button" class="repeat-label" class:sure={dropping === id} title="Tekrarı sil" onclick={() => dropRepeat(id)}>{dropping === id ? 'Tekrar silinsin mi?' : EVERY_NAMES[repeatById.get(id)!.every]}</button>
{/snippet}

{#if layout === 'full'}
  <section class="module" data-size={size}>
    <header>
      <button type="button" class="title" title="Bugüne dön" onclick={() => (anchor = null)}>{title.format(toDate(`${month}-01`))}</button>
      {#if feeds.length === 0}<button type="button" class="nav connect" title="Google ya da Apple takvimini bağla" onclick={app.calendar.setup}>Bağla</button>{/if}
      <button type="button" class="nav" aria-label="Takvimde ara" title="Gün ya da görev ara" aria-expanded={searching} onclick={() => (searching ? closeSearch() : (searching = true))}>⌕</button>
      <button type="button" class="nav" aria-label={week ? 'Önceki hafta' : 'Önceki ay'} onclick={() => go(-1)}>‹</button>
      <button type="button" class="nav" aria-label={week ? 'Sonraki hafta' : 'Sonraki ay'} onclick={() => go(1)}>›</button>
    </header>
    {#if searching}
      <input
        class="input"
        type="text"
        maxlength="60"
        placeholder="18, 31 temmuz, kira, anneler günü…"
        aria-label="Gün ya da görev ara"
        use:autoFocus
        use:keyboardFocus={app.keyboard}
        bind:value={query}
        onkeydown={(e) => {
          if (e.key === 'Enter' && hits.length > 0) openDay(hits[0].day)
          else if (e.key === 'Escape') closeSearch()
        }}
      />
      {#each hits as h, i (i)}
        {@render soon({ text: h.label, due: h.day })}
      {:else}
        {#if query.trim()}<p class="empty">Bulunamadı.</p>{/if}
      {/each}
    {/if}
    <div class="grid">
      {#each ['Pt', 'Sa', 'Ça', 'Pe', 'Cu', 'Ct', 'Pz'] as name (name)}<span class="head">{name}</span>{/each}
      {#each days as d (d)}
        {@const tasks = dueOn(app.state.cards, d)}
        {@const waiting = tasks.filter((t) => t.column !== 'done').length}
        {@const ahead = repeatsOn(app.state.repeats, d, today).length}
        {@const marks = specialOf(d)}
        {@const events = eventsOf(d)}
        <button
          type="button"
          class="day num"
          class:other={d.slice(0, 7) !== month}
          class:today={d === today}
          class:selected={d === selected}
          class:holiday={marks.some((m) => m.off)}
          class:special={marks.length > 0 && !marks[0].off}
          title={marks.map((m) => m.name).join(' · ') || undefined}
          class:over={d === over}
          aria-label="{[longDay(d), ...marks.map((m) => m.name)].join(', ')}{tasks.length + ahead ? `, ${tasks.length + ahead} görev` : ''}{events.length ? `, ${events.length} etkinlik` : ''}"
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
          <span class="dots" aria-hidden="true">
            {#if tasks.length + ahead > 0}<span class="dot" class:late={waiting > 0 && d < today} class:finished={waiting + ahead === 0} class:repeat={tasks.length === 0}></span>{/if}
            {#each [...new Set(events.map((e) => colorOf(e.feed)))].slice(0, 3) as color (color)}<span class="dot" style:background={color}></span>{/each}
          </span>
        </button>
      {/each}
    </div>
    {#if selected}
      <div class="agenda">
        <header>
          <span class="label">{longDay(selected)}</span>
          <button type="button" class="nav" aria-label="Bu güne görev ekle" title="Görev ekle" onclick={() => ((adding = true), (draft = ''), (every = null))}>+</button>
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
          <!-- mousedown engellenir: secim yaparken yazi alani odagi (ve yazilan) kaybolmasin. -->
          <div class="every" role="group" aria-label="Tekrar">
            {#each [null, ...EVERY] as option (option)}
              <button type="button" class:on={every === option} aria-pressed={every === option} onmousedown={(e) => e.preventDefault()} onclick={() => (every = option)}>{option ? EVERY_NAMES[option] : 'Bir kez'}</button>
            {/each}
          </div>
        {/if}
        {#each specialOf(selected) as s (s.name)}
          <div class="task">
            <span class="mark star" class:off={s.off} aria-hidden="true">★</span>
            <span class="text">{s.name}</span>
            {#if s.off}<span class="off-label">{s.off === 'full' ? 'resmî tatil' : 'öğleden sonra tatil'}</span>{/if}
          </div>
        {/each}
        {#each eventsOf(selected) as e, i (i)}
          <div class="task">
            <span class="bar" style:background={colorOf(e.feed)} aria-hidden="true"></span>
            <span class="time num">{timeOn(e, selected)}</span>
            <span class="text">{e.title}{#if e.place}<span class="place">{e.place}</span>{/if}</span>
          </div>
        {/each}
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
            {#if c.repeatId && repeatById.has(c.repeatId)}{@render repeatLabel(c.repeatId)}{/if}
            <button type="button" class="nav" title="Tarihi kaldır" aria-label="{c.text}: tarihi kaldır" onclick={() => app.cards.setDue(c.id, null)}>×</button>
          </div>
        {/each}
        {#each repeating as r (r.id)}
          <div class="task">
            <span class="mark" aria-hidden="true">↻</span>
            <span class="text">{r.text}</span>
            {@render repeatLabel(r.id)}
          </div>
        {/each}
        {#if list.length + repeating.length + specialOf(selected).length + eventsOf(selected).length === 0 && !adding}<p class="empty">Görev yok.</p>{/if}
      </div>
    {:else if next.length > 0}
      <div class="agenda">
        {#if size === 'l'}<span class="label">Yaklaşan</span>{/if}
        {#each next as c (c.key)}
          {@render soon(c)}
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
    height: 28px;
    padding: 0 0 6px;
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
  .day.special {
    color: var(--accent);
    font-weight: 700;
  }
  /* Koyu zemin: kirmizi rakam, kirmizi bir arka plan gorselinin ustunde de okunsun. */
  .day.holiday {
    background: color-mix(in srgb, var(--bg) 70%, transparent);
    color: var(--important);
    font-weight: 700;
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
  .connect {
    font-size: 12px;
  }
  .bar {
    flex: none;
    align-self: stretch;
    width: 3px;
    min-height: 14px;
    border-radius: 2px;
  }
  .time {
    flex: none;
    color: var(--muted);
    font-size: 12px;
  }
  .place {
    display: block;
    color: var(--muted);
    font-size: 12px;
  }
  .dots {
    position: absolute;
    right: 0;
    bottom: 2px;
    left: 0;
    display: flex;
    justify-content: center;
    gap: 2px;
  }
  .dot {
    width: 5px;
    height: 5px;
    border-radius: 50%;
    background: var(--warn);
  }
  /* Bugunun zemini vurgu renginde: ayni renkte nokta kaybolmasin. */
  .today .dots {
    bottom: 1px;
    width: fit-content;
    margin: 0 auto;
    padding: 1px 3px;
    border-radius: 999px;
    background: #101318;
  }
  .today .dots:not(:has(.dot)) {
    display: none;
  }
  .dot.repeat {
    box-sizing: border-box;
    border: 1.5px solid var(--warn);
    background: none;
  }
  .every {
    display: flex;
    flex-wrap: wrap;
    gap: 4px;
  }
  .every button,
  .repeat-label {
    padding: 1px 8px;
    border: 1px solid color-mix(in srgb, var(--text) 20%, transparent);
    border-radius: 999px;
    color: var(--muted);
    font-size: 12px;
    white-space: nowrap;
  }
  .every .on {
    border-color: var(--accent);
    color: var(--accent);
  }
  .repeat-label:hover,
  .repeat-label.sure {
    border-color: var(--important);
    color: var(--text);
  }
  .mark {
    width: 18px;
    color: var(--muted);
    text-align: center;
  }
  .star {
    color: var(--accent);
  }
  .star.off {
    color: var(--important);
  }
  .off-label {
    color: var(--muted);
    font-size: 12px;
    white-space: nowrap;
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
