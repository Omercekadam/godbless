<script lang="ts">
  import { tick } from 'svelte'
  import type { Action } from 'svelte/action'
  import { keyboardFocus } from '../lib/actions/keyboard'
  import { COLORS, MAX_NOTE, MAX_TITLE, noteTitle, type CardColor } from '../lib/cards/cards'
  import { addItem, blockAt, enterInItem, eraseBack, hasItems, toBlocks, toggleItem, toItems, writeBlock, type Block } from '../lib/cards/checklist'
  import type { AppState } from '../lib/state/app.svelte'

  // Not defteri gorunumu (Faz 4): baslik + icerik, yazdikca kaydedilir. Baslik bossa ilk cumle baslik olur.
  // Maddeler yazarken de kutucukludur: her madde kendi alani, aradaki duz satirlar tek alan. Enter yeni madde acar,
  // bos maddede Enter listeden cikar, madde basinda geri silme duz yaziya cevirir.
  // Esc ya da disari tiklama kapatir; bos not kapaninca silinir.
  let { app }: { app: AppState } = $props()

  const note = $derived(app.state.cards.items.find((c) => c.id === app.state.openNote && c.deletedAt === undefined) ?? null)
  const COLOR_NAMES: Record<CardColor, string> = { plain: 'Düz', accent: 'Mavi', warn: 'Sarı', ok: 'Yeşil' }

  const blocks = $derived(toBlocks(note?.text ?? ''))
  let list = $state<HTMLElement>()
  let focused = $state(-1)
  let showOld = $state(false)

  const old = $derived(note ? app.history.of(note.id) : [])
  const today = $derived(new Date(app.state.now).toDateString())
  const hm = new Intl.DateTimeFormat('tr-TR', { hour: '2-digit', minute: '2-digit' })
  const dayHm = new Intl.DateTimeFormat('tr-TR', { day: 'numeric', month: 'short', hour: '2-digit', minute: '2-digit' })
  const when = (at: number) => (new Date(at).toDateString() === today ? `Bugün ${hm.format(at)}` : dayHm.format(at))
  const who = (by?: 'claude') => (by ? 'Claude düzenledi' : 'Sen yazdın')

  const field = (i: number) => list?.querySelectorAll('textarea')[i]

  function caret(i: number, at: number) {
    const el = field(i)
    el?.focus()
    el?.setSelectionRange(at, at)
  }

  // Alan sayisi degisebilir: hedef alan once odaklanir ki silinen alan klavyeyi birakmasin.
  async function put(next: { text: string; at: number }) {
    if (!note) return
    const after = toBlocks(next.text)
    const i = blockAt(after, next.at)
    field(i)?.focus()
    app.notes.update(note.id, { text: next.text })
    await tick()
    caret(i, Math.max(0, next.at - after[i].start))
  }

  function onInput(b: Block, el: HTMLTextAreaElement) {
    if (!note) return
    const next = writeBlock(note.text, b, el.value, el.selectionStart)
    const after = toBlocks(next.text)
    if (after.length === blocks.length && after.every((x, i) => x.kind === blocks[i].kind)) app.notes.update(note.id, { text: next.text })
    else void put(next)
  }

  function onKey(e: KeyboardEvent, b: Block, i: number) {
    const el = e.currentTarget as HTMLTextAreaElement
    if (!note || e.isComposing || el.selectionStart !== el.selectionEnd) return
    const at = el.selectionStart
    let next: { text: string; at: number } | null = null
    if (e.key === 'Enter') next = b.kind === 'item' ? enterInItem(note.text, b.start + at) : null
    else if (e.key === 'Backspace' && at === 0) next = eraseBack(note.text, b)
    else if (e.key === 'ArrowUp' && i > 0 && !el.value.slice(0, at).includes('\n') && (at === 0 || oneRow(el))) {
      e.preventDefault()
      return caret(i - 1, blocks[i - 1].text.length)
    } else if (e.key === 'ArrowDown' && i < blocks.length - 1 && !el.value.slice(at).includes('\n') && (at === el.value.length || oneRow(el))) {
      e.preventDefault()
      return caret(i + 1, 0)
    }
    if (!next) return
    e.preventDefault()
    void put(next)
  }
  const oneRow = (el: HTMLElement) => el.clientHeight < 40

  // Imlecin oldugu (ya da secili) satirlari maddeye, maddeyi duz yaziya cevirir. Hicbir alan secili degilse yeni madde.
  function convert() {
    if (!note) return
    const [b, el] = [blocks[focused], field(focused)]
    if (!b || !el) return void put(addItem(note.text))
    if (b.kind === 'text') {
      const made = toItems(note.text, b.start + el.selectionStart, b.start + el.selectionEnd)
      return void put({ text: made.text, at: made.to })
    }
    const plain = eraseBack(note.text, b)
    if (plain) void put({ text: plain.text, at: plain.at + el.selectionStart })
  }

  // Duz not yazmaya hazir acilir; maddeli notta kutular tiklanacagi icin klavye istenmez.
  const focusPlain: Action<HTMLTextAreaElement, number> = (node, i) => {
    if (i === 0 && node.isConnected && !opened && note && !hasItems(note.text)) requestAnimationFrame(() => (node.focus(), node.setSelectionRange(node.value.length, node.value.length)))
    opened = true
  }
  let opened = false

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
        spellcheck="false"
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

    <!-- Bos alana tiklamak son satira goturur; klavyeyle Tab ayni isi yapar. -->
    <div class="body" role="presentation" bind:this={list} onclick={(e) => e.target === e.currentTarget && caret(blocks.length - 1, blocks[blocks.length - 1].text.length)}>
      {#each blocks as b, i (i)}
        <div class="row" class:item={b.kind === 'item'} class:done={b.done}>
          {#if b.kind === 'item'}
            <button type="button" class="check" role="checkbox" aria-checked={b.done} aria-label={b.text || 'Boş madde'} onclick={() => app.notes.update(note.id, { text: toggleItem(note.text, b.line) })}>
              {#if b.done}<svg viewBox="0 0 16 16" aria-hidden="true"><path d="m4 8.4 2.6 2.6L12 5.4" /></svg>{/if}
            </button>
          {/if}
          <textarea
            rows="1"
            spellcheck="false"
            maxlength={MAX_NOTE - note.text.length + b.text.length}
            placeholder={note.text === '' ? 'Yaz…' : b.kind === 'item' ? 'Madde' : ''}
            aria-label={b.kind === 'item' ? 'Madde yazısı' : 'Not içeriği'}
            value={b.text}
            use:focusPlain={i}
            use:keyboardFocus={app.keyboard}
            onfocus={() => (focused = i)}
            onblur={() => focused === i && (focused = -1)}
            onkeydown={(e) => onKey(e, b, i)}
            oninput={(e) => onInput(b, e.currentTarget)}
          ></textarea>
        </div>
      {/each}
      <button type="button" class="more" onmousedown={(e) => e.preventDefault()} onclick={() => note && put(addItem(note.text))}>+ Madde ekle</button>
    </div>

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
      <button type="button" class="pill" onmousedown={(e) => e.preventDefault()} onclick={convert}>{blocks[focused]?.kind === 'item' ? 'Düz yazı yap' : 'Madde yap'}</button>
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
    display: flex;
    flex-direction: column;
    gap: 6px;
    overflow-y: auto;
    cursor: text;
    font-size: 16px;
    line-height: 1.5;
  }
  .row {
    flex: none;
    display: flex;
    gap: 10px;
  }
  /* Sondaki duz yazi kalan yeri kaplar: neresine tiklansa yazilir. */
  .row:nth-last-child(2):not(.item) {
    flex: 1 0 auto;
  }
  .row .check {
    margin-top: 0.18em;
  }
  textarea {
    flex: 1;
    min-width: 0;
    padding: 0;
    resize: none;
    overflow: hidden;
    line-height: inherit;
    field-sizing: content;
  }
  .done textarea {
    opacity: 0.62;
    text-decoration: line-through;
  }
  .more {
    flex: none;
    align-self: flex-start;
    padding: 4px 0;
    border: 0;
    background: none;
    color: var(--ink);
    font: inherit;
    font-size: 15px;
    font-weight: 550;
    cursor: pointer;
  }
  .more:hover {
    text-decoration: underline;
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
