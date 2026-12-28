<script lang="ts">
  import { untrack } from 'svelte'
  import { autoFocus } from '../lib/actions/autoFocus'
  import { keyboardFocus } from '../lib/actions/keyboard'
  import { COLORS, MAX_NOTE, MAX_TITLE, noteTitle, type CardColor } from '../lib/cards/cards'
  import { appendItem, enterInItem, hasItems, toggleItem, toItems } from '../lib/cards/checklist'
  import type { AppState } from '../lib/state/app.svelte'
  import NoteLines from './NoteLines.svelte'

  // Not defteri gorunumu (Faz 4): baslik + icerik, yazdikca kaydedilir. Baslik bossa ilk cumle baslik olur.
  // Maddeli not once okunur halde acilir (kutular tiklanir); yaziya tiklayinca metin kutusuna gecer.
  // Esc ya da disari tiklama kapatir; bos not kapaninca silinir.
  let { app }: { app: AppState } = $props()

  const note = $derived(app.state.cards.items.find((c) => c.id === app.state.openNote && c.deletedAt === undefined) ?? null)
  const COLOR_NAMES: Record<CardColor, string> = { plain: 'Düz', accent: 'Mavi', warn: 'Sarı', ok: 'Yeşil' }

  let writing = $state(untrack(() => !note || !hasItems(note.text)))
  let area = $state<HTMLTextAreaElement>()
  let item = $state('')
  let showOld = $state(false)

  const old = $derived(note ? app.history.of(note.id) : [])
  const today = $derived(new Date(app.state.now).toDateString())
  const hm = new Intl.DateTimeFormat('tr-TR', { hour: '2-digit', minute: '2-digit' })
  const dayHm = new Intl.DateTimeFormat('tr-TR', { day: 'numeric', month: 'short', hour: '2-digit', minute: '2-digit' })
  const when = (at: number) => (new Date(at).toDateString() === today ? `Bugün ${hm.format(at)}` : dayHm.format(at))
  const who = (by?: 'claude') => (by ? 'Claude düzenledi' : 'Sen yazdın')

  function put(next: { text: string }, at: number) {
    if (!note || !area) return
    app.notes.update(note.id, { text: next.text })
    area.value = next.text
    area.setSelectionRange(at, at)
    area.focus()
  }

  function makeItems() {
    if (!note) return
    if (!writing) {
      writing = true
      return
    }
    if (!area) return
    const next = toItems(note.text, area.selectionStart, area.selectionEnd)
    put(next, next.to)
  }

  function onKey(e: KeyboardEvent) {
    if (e.key !== 'Enter' || e.shiftKey || e.isComposing || !note || !area || area.selectionStart !== area.selectionEnd) return
    const next = enterInItem(note.text, area.selectionStart)
    if (!next) return
    e.preventDefault()
    put(next, next.at)
  }

  function addItem() {
    if (note && item.trim()) app.notes.update(note.id, { text: appendItem(note.text, item) })
    item = ''
  }

  function remove() {
    if (!note) return
    const id = note.id
    app.state.openNote = null
    app.cards.remove(id)
  }
</script>

<svelte:window onkeydown={(e) => e.key === 'Escape' && app.notes.close()} />

{#if note}
  <div class="backdrop" role="presentation" onclick={app.notes.close}></div>
  <div class="sheet paper color-{note.color}" role="dialog" aria-label="Not: {noteTitle(note)}">
    <header>
      <input
        class="title"
        type="text"
        maxlength={MAX_TITLE}
        placeholder={noteTitle({ title: '', text: note.text }) === 'Başlıksız not' ? 'Başlık' : noteTitle({ title: '', text: note.text })}
        aria-label="Başlık"
        value={note.title}
        use:keyboardFocus={app.keyboard}
        oninput={(e) => app.notes.update(note.id, { title: e.currentTarget.value })}
      />
      <button type="button" class="x" aria-label="Kapat" title="Kapat" onclick={app.notes.close}>
        <svg viewBox="0 0 16 16" aria-hidden="true"><path d="m3.5 3.5 9 9M12.5 3.5l-9 9" /></svg>
      </button>
    </header>

    {#if note.aiAt !== undefined}
      <p class="claude">
        {#if app.history.canUndoAi(note.id)}
          Bu notu Claude düzenledi.
          <button type="button" class="link" onclick={() => app.history.undoAi(note.id)}>Geri al</button>
        {:else}
          Bu notu Claude yazdı.
        {/if}
      </p>
    {/if}

    {#if writing}
      <textarea
        class="body"
        maxlength={MAX_NOTE}
        placeholder="Yaz…"
        aria-label="Not içeriği"
        value={note.text}
        bind:this={area}
        use:autoFocus
        use:keyboardFocus={app.keyboard}
        onkeydown={onKey}
        onblur={() => (writing = !hasItems(note.text))}
        oninput={(e) => app.notes.update(note.id, { text: e.currentTarget.value })}
      ></textarea>
    {:else}
      <!-- Klavyeyle ayni is alttaki "Yazıyı düzenle" dugmesindedir. -->
      <div class="body read" role="presentation" onclick={() => (writing = true)}>
        <NoteLines text={note.text} ontoggle={(i) => app.notes.update(note.id, { text: toggleItem(note.text, i) })} />
      </div>
      <input
        class="item"
        type="text"
        maxlength="280"
        placeholder="Madde ekle, Enter"
        aria-label="Madde ekle"
        bind:value={item}
        use:keyboardFocus={app.keyboard}
        onkeydown={(e) => e.key === 'Enter' && addItem()}
        onblur={addItem}
      />
    {/if}

    {#if showOld}
      <section class="old" aria-label="Eski halleri">
        {#if note.by}
          <div class="version"><span class="num">{when(note.updatedAt ?? note.createdAt)}</span><span>Claude düzenledi (şimdiki)</span></div>
        {/if}
        {#each old as v (v.until)}
          <div class="version" title={v.text.slice(0, 400)}>
            <span class="num">{when(v.at)}</span>
            <span class="peek">{who(v.by)}: {v.text.replace(/\s+/g, ' ').trim().slice(0, 90) || noteTitle(v)}</span>
            <button type="button" class="link" onclick={() => app.history.restore(note.id, v)}>Bu hâle dön</button>
          </div>
        {/each}
      </section>
    {/if}

    <footer>
      {#each COLORS as c (c)}
        <button
          type="button"
          class="swatch paper color-{c}"
          class:on={note.color === c}
          aria-label="Renk: {COLOR_NAMES[c]}"
          aria-pressed={note.color === c}
          onclick={() => app.notes.update(note.id, { color: c })}
        ></button>
      {/each}
      <!-- Dugmeye basinca metin kutusu odagi ve secimi kaybetmesin. -->
      <button type="button" class="pill" onmousedown={(e) => e.preventDefault()} onclick={makeItems}>{writing ? 'Madde yap' : 'Yazıyı düzenle'}</button>
      {#if note.text.length > MAX_NOTE - 500}<span class="num">{note.text.length} / {MAX_NOTE}</span>{/if}
      <span class="spacer"></span>
      {#if old.length > 0}<button type="button" class="pill" aria-expanded={showOld} onclick={() => (showOld = !showOld)}>Eski halleri</button>{/if}
      <button type="button" class="pill" class:on={note.pinnedAt} aria-pressed={!!note.pinnedAt} onclick={() => app.notes.pin(note.id, !note.pinnedAt)}>{note.pinnedAt ? 'Sabitli' : 'Başa sabitle'}</button>
      <button type="button" class="pill" class:on={note.hiddenFromAi} aria-pressed={!!note.hiddenFromAi} onclick={() => app.notes.hide(note.id, !note.hiddenFromAi)}>{note.hiddenFromAi ? 'Claude görmüyor' : 'Claude görmesin'}</button>
      <button type="button" class="pill" onclick={remove}>Çöpe at</button>
    </footer>
  </div>
{/if}

<style>
  .backdrop {
    position: fixed;
    inset: 0;
    z-index: 20;
    background: color-mix(in srgb, var(--bg) 65%, transparent);
  }
  .sheet {
    position: fixed;
    z-index: 21;
    top: 50%;
    left: 50%;
    transform: translate(-50%, -50%);
    width: min(720px, calc(100% - 24px));
    height: min(600px, calc(100% - 48px));
    display: flex;
    flex-direction: column;
    gap: 10px;
    padding: 18px 20px;
    border-radius: calc(var(--radius) * 1.2);
    box-sizing: border-box;
  }
  header {
    display: flex;
    align-items: center;
    gap: 10px;
  }
  input,
  textarea {
    border: 0;
    background: transparent;
    color: var(--ink);
    font: inherit;
  }
  .title,
  .paper textarea,
  .paper .title:focus-visible {
    outline: none;
  }
  .title {
    flex: 1;
    min-width: 0;
    padding: 2px 0;
    font-size: 22px;
    font-weight: 650;
  }
  input::placeholder,
  textarea::placeholder {
    color: color-mix(in srgb, var(--ink) 62%, transparent);
  }
  .x {
    display: grid;
    place-items: center;
    width: 32px;
    height: 32px;
    padding: 0;
    border: 0;
    border-radius: 50%;
    background: transparent;
    color: var(--ink);
    cursor: pointer;
  }
  .x:hover {
    background: color-mix(in srgb, var(--ink) 12%, transparent);
  }
  .x svg {
    width: 16px;
    height: 16px;
    fill: none;
    stroke: currentColor;
    stroke-width: 1.8;
    stroke-linecap: round;
  }
  .claude {
    margin: 0;
    font-size: 13px;
    font-weight: 550;
  }
  .body {
    flex: 1;
    min-height: 0;
    padding: 0;
    resize: none;
    font-size: 16px;
    line-height: 1.5;
  }
  .read {
    display: flex;
    flex-direction: column;
    gap: 6px;
    overflow-y: auto;
    cursor: text;
  }
  .item {
    padding: 8px 0;
    border-top: 1px solid color-mix(in srgb, var(--ink) 28%, transparent);
    font-size: 15px;
  }
  .paper .item:focus-visible {
    outline: none;
    border-top: 2px solid var(--ink);
    padding-top: 7px;
  }
  .old {
    display: flex;
    flex-direction: column;
    gap: 6px;
    max-height: 132px;
    padding-top: 8px;
    border-top: 1px solid color-mix(in srgb, var(--ink) 28%, transparent);
    overflow-y: auto;
    font-size: 13px;
  }
  .version {
    display: flex;
    gap: 14px;
  }
  .version .num {
    flex: none;
    min-width: 92px;
  }
  .peek {
    flex: 1;
    min-width: 0;
    overflow: hidden;
    text-overflow: ellipsis;
    white-space: nowrap;
  }
  footer {
    display: flex;
    flex-wrap: wrap;
    align-items: center;
    gap: 8px;
  }
  .spacer {
    flex: 1;
  }
  .swatch {
    width: 22px;
    height: 22px;
    padding: 0;
    border: 1px solid rgb(0 0 0 / 0.35);
    border-radius: 50%;
    cursor: pointer;
  }
  .swatch.on {
    box-shadow: 0 0 0 2px #22241f;
  }
  .pill {
    padding: 5px 11px;
    border: 1px solid var(--ink);
    border-radius: 8px;
    background: transparent;
    color: var(--ink);
    font: inherit;
    font-weight: 550;
    cursor: pointer;
  }
  .pill:hover {
    background: color-mix(in srgb, var(--ink) 10%, transparent);
  }
  .pill.on {
    background: var(--ink);
    color: var(--paper);
  }
  .link {
    flex: none;
    padding: 0;
    border: 0;
    background: none;
    color: var(--ink);
    font: inherit;
    font-weight: 600;
    text-decoration: underline;
    cursor: pointer;
  }
</style>
