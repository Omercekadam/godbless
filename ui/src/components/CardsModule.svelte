<script lang="ts">
  import { autoFocus } from '../lib/actions/autoFocus'
  import { keyboardFocus } from '../lib/actions/keyboard'
  import { dayKey, shortDay } from '../lib/calendar/days'
  import { CARD_DRAG, COLORS, COLUMNS, visible, type CardColor, type Column, type TaskCard } from '../lib/cards/cards'
  import type { ModuleSize } from '../lib/profiles/profiles'
  import type { AppState } from '../lib/state/app.svelte'

  // Gorevler (spec 7): Bugun / Sirada / Bitti (notlar Faz 4'te ayri modul: NotesModule). Seritte gorunmez. Kart surukle-birakla tasinir,
  // cift tiklayinca duzenlenir. Duzenleme ve ekleme klavye ister (keyboardFocus).
  let { app, size, layout }: { app: AppState; size: ModuleSize; layout: 'strip' | 'full' } = $props()

  const NAMES: Record<Column, string> = { today: 'Bugün', next: 'Sırada', done: 'Bitti' }
  const COLOR_NAMES: Record<CardColor, string> = { plain: 'Düz', accent: 'Mavi', warn: 'Sarı', ok: 'Yeşil' }
  type Lane = Column
  const lanes: Lane[] = COLUMNS
  const laneName = (l: Lane) => NAMES[l]
  const toColumn = (l: Lane): Column => l

  let adding = $state<Lane | null>(null)
  let draft = $state('')
  let editing = $state<string | null>(null)
  let editDraft = $state('')
  let dragId = $state<string | null>(null)

  const today = $derived(dayKey(app.state.now))
  const items = (l: Lane) => visible(app.state.cards, toColumn(l))

  function submitAdd(l: Lane) {
    if (draft.trim()) app.cards.add(draft, toColumn(l))
    draft = ''
    adding = null
  }

  function startEdit(c: TaskCard) {
    editing = c.id
    editDraft = c.text
  }

  function submitEdit(id: string) {
    if (editDraft.trim()) app.cards.update(id, { text: editDraft })
    editing = null
  }

  function cycleColor(c: TaskCard) {
    app.cards.update(c.id, { color: COLORS[(COLORS.indexOf(c.color) + 1) % COLORS.length] })
  }

  const DAY = 86_400_000
  const edited = (c: TaskCard) => c.aiAt !== undefined && app.state.now - c.aiAt < DAY && app.history.canUndoAi(c.id)

  function onKey(e: KeyboardEvent, submit: () => void, cancel: () => void) {
    if (e.key === 'Enter') {
      e.preventDefault()
      submit()
    } else if (e.key === 'Escape') cancel()
  }
</script>

{#if layout === 'full'}
  <section class="module" data-size={size}>
    {#each lanes as lane (lane)}
      <div
        class="lane"
        role="list"
        aria-label={laneName(lane)}
        ondragover={(e) => e.preventDefault()}
        ondrop={(e) => {
          e.preventDefault()
          if (dragId) app.cards.move(dragId, toColumn(lane))
          dragId = null
        }}
      >
        <header>
          <span class="lane-name">{laneName(lane)}</span>
          <span class="count num">{items(lane).length}</span>
          <button type="button" class="add" aria-label="{laneName(lane)} için ekle" onclick={() => ((adding = lane), (draft = ''))}>+</button>
        </header>
        {#if adding === lane}
          <input
            class="input"
            type="text"
            maxlength="280"
            placeholder="Yaz, Enter"
            aria-label="Yeni kart"
            use:autoFocus
            bind:value={draft}
            use:keyboardFocus={app.keyboard}
            onkeydown={(e) => onKey(e, () => submitAdd(lane), () => (adding = null))}
            onblur={() => submitAdd(lane)}
          />
        {/if}
        {#each items(lane) as c (c.id)}
          <div
            class="card color-{c.color}"
            class:done={c.column === 'done'}
            role="listitem"
            draggable={editing !== c.id}
            ondragstart={(e) => {
              dragId = c.id
              e.dataTransfer?.setData(CARD_DRAG, c.id)
            }}
            ondragend={() => (dragId = null)}
            ondblclick={() => startEdit(c)}
          >
            {#if editing === c.id}
              <input
                class="input"
                type="text"
                maxlength="280"
                aria-label="Kartı düzenle"
                use:autoFocus
                bind:value={editDraft}
                use:keyboardFocus={app.keyboard}
                onkeydown={(e) => onKey(e, () => submitEdit(c.id), () => (editing = null))}
                onblur={() => submitEdit(c.id)}
              />
            {:else}
              <span class="text">
                {c.text}
                {#if c.due}<span class="due" class:late={c.due < today && c.column !== 'done'}>{c.due === today ? 'bugün' : shortDay(c.due)}</span>{/if}
                {#if c.owner || edited(c)}
                  <span class="claude">
                    {#if c.owner}{c.column === 'done' ? 'Claude yaptı' : "Claude'da"}{:else}Claude düzenledi{/if}
                    {#if edited(c)}<button type="button" onclick={() => app.history.undoAi(c.id)}>Geri al</button>{/if}
                  </span>
                {/if}
              </span>
              <span class="tools">
                <button type="button" title="Renk: {COLOR_NAMES[c.color]}" aria-label="Rengi değiştir" onclick={() => cycleColor(c)}>●</button>
                <label class="date" title="Tarih ver">
                  <span aria-hidden="true">▦</span>
                  <input
                    type="date"
                    aria-label="Görevin tarihi"
                    value={c.due ?? ''}
                    onclick={(e) => e.currentTarget.showPicker?.()}
                    onchange={(e) => app.cards.setDue(c.id, e.currentTarget.value || null)}
                  />
                </label>
                {#if app.state.settings.aiRead && c.column !== 'done'}
                  <button type="button" class="give" title={c.owner ? "Claude'dan geri al" : "Claude'a ver"} aria-label="Claude'a ver" aria-pressed={!!c.owner} onclick={() => app.cards.assign(c.id, !c.owner)}>Claude</button>
                {/if}
                {#if c.column !== 'done'}
                  <button type="button" title="Bitti" aria-label="Bitti olarak işaretle" onclick={() => app.cards.move(c.id, 'done')}>✓</button>
                {/if}
                <button type="button" title="Sil" aria-label="Kartı sil" onclick={() => app.cards.remove(c.id)}>×</button>
              </span>
            {/if}
          </div>
        {/each}
      </div>
    {/each}
  </section>
{/if}

<style>
  .module {
    display: grid;
    grid-template-columns: repeat(3, minmax(0, 1fr));
    /* Sutunlar en uzun listeye kadar uzar; yoksa kaydirinca bos sutuna kart birakilamaz. */
    grid-template-rows: minmax(max-content, 1fr);
    height: 100%;
    box-sizing: border-box;
    gap: 8px;
    padding: 8px;
    min-height: 0;
    overflow-y: auto;
  }
  .lane {
    display: flex;
    flex-direction: column;
    gap: 6px;
    min-height: 60px;
  }
  header {
    display: flex;
    align-items: center;
    gap: 6px;
  }
  .lane-name {
    color: var(--muted);
    font-size: 12px;
    letter-spacing: var(--label-spacing);
  }
  .count {
    color: var(--muted);
    font-size: 11px;
  }
  .add {
    margin-left: auto;
    padding: 0 6px;
    border: 0;
    background: transparent;
    color: var(--muted);
    font: inherit;
    cursor: pointer;
  }
  .add:hover {
    color: var(--accent);
  }
  .card {
    position: relative;
    display: flex;
    gap: 4px;
    padding: 6px 8px;
    border-radius: calc(var(--radius) * 0.6);
    border-left: 3px solid color-mix(in srgb, var(--text) 25%, transparent);
    background: color-mix(in srgb, var(--text) 6%, var(--card));
    font-size: 13px;
    cursor: grab;
  }
  [data-size='s'] .card {
    padding: 3px 6px;
    font-size: 12px;
  }
  [data-size='l'] .card {
    padding: 10px 12px;
    font-size: 16px;
  }
  .card.color-accent {
    border-left-color: var(--accent);
  }
  .card.color-warn {
    border-left-color: var(--warn);
  }
  .card.color-ok {
    border-left-color: var(--ok);
  }
  .card.done .text {
    color: var(--muted);
    text-decoration: line-through;
  }
  .text {
    flex: 1;
    min-width: 0;
    overflow-wrap: anywhere;
  }
  /* Dugmeler yazinin ustunde belirir; gizliyken yer kaplayip yaziyi daraltmaz. */
  .tools {
    position: absolute;
    top: 3px;
    right: 4px;
    display: flex;
    gap: 2px;
    padding: 1px 4px;
    border-radius: 6px;
    background: color-mix(in srgb, var(--text) 10%, var(--bg));
    opacity: 0;
  }
  .card:hover .tools,
  .card:focus-within .tools {
    opacity: 1;
  }
  .tools button {
    padding: 0 3px;
    border: 0;
    background: transparent;
    color: var(--muted);
    font: inherit;
    cursor: pointer;
  }
  .claude {
    display: block;
    color: var(--accent);
    font-size: 0.86em;
    font-weight: 550;
  }
  .claude button {
    margin-left: 6px;
    padding: 0;
    border: 0;
    background: none;
    color: var(--text);
    font: inherit;
    text-decoration: underline;
    cursor: pointer;
  }
  /* Bitti: ustu cizili yalnizca gorevin metnidir. */
  .card.done .claude {
    display: inline-block;
    width: 100%;
    text-decoration: none;
  }
  .tools .give {
    font-size: 11px;
  }
  .tools .give[aria-pressed='true'] {
    color: var(--accent);
  }
  .due {
    margin-left: 4px;
    color: var(--accent);
    font-size: 11px;
    white-space: nowrap;
  }
  .due.late {
    color: color-mix(in srgb, var(--important) 65%, var(--text));
    font-weight: 600;
  }
  .date {
    position: relative;
    padding: 0 3px;
    color: var(--muted);
  }
  .date:hover {
    color: var(--accent);
  }
  .date input {
    position: absolute;
    inset: 0;
    width: 100%;
    opacity: 0;
    cursor: pointer;
  }
  .tools button:hover {
    color: var(--accent);
  }
  .input {
    width: 100%;
    box-sizing: border-box;
    padding: 4px 6px;
    border: 1px solid var(--accent);
    border-radius: 4px;
    background: var(--bg);
    color: var(--text);
    font: inherit;
    font-size: 13px;
  }
</style>
