<script lang="ts">
  import { autoFocus } from '../lib/actions/autoFocus'
  import { keyboardFocus } from '../lib/actions/keyboard'
  import { COLORS, MAX_NOTE, MAX_TITLE, noteTitle, type CardColor } from '../lib/cards/cards'
  import type { AppState } from '../lib/state/app.svelte'

  // Not defteri gorunumu (Faz 4): baslik + icerik, yazdikca kaydedilir. Baslik bossa ilk cumle baslik olur.
  // Esc ya da disari tiklama kapatir; bos not kapaninca silinir.
  let { app }: { app: AppState } = $props()

  const note = $derived(app.state.cards.items.find((c) => c.id === app.state.openNote) ?? null)
  const COLOR_NAMES: Record<CardColor, string> = { plain: 'Düz', accent: 'Mavi', warn: 'Sarı', ok: 'Yeşil' }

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
  <div class="sheet color-{note.color}" role="dialog" aria-label="Not: {noteTitle(note)}">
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
    <textarea
      class="body"
      maxlength={MAX_NOTE}
      placeholder="Yaz…"
      aria-label="Not içeriği"
      value={note.text}
      use:autoFocus
      use:keyboardFocus={app.keyboard}
      oninput={(e) => app.notes.update(note.id, { text: e.currentTarget.value })}
    ></textarea>
    <footer>
      {#each COLORS as c (c)}
        <button
          type="button"
          class="swatch color-{c}"
          class:on={note.color === c}
          aria-label="Renk: {COLOR_NAMES[c]}"
          aria-pressed={note.color === c}
          onclick={() => app.notes.update(note.id, { color: c })}
        ></button>
      {/each}
      <span class="muted num">{note.text.length} / {MAX_NOTE}</span>
      <span class="spacer"></span>
      <button type="button" class="link" aria-pressed={!!note.pinnedAt} onclick={() => app.notes.pin(note.id, !note.pinnedAt)}>{note.pinnedAt ? 'Sabitlemeyi kaldır' : 'Başa sabitle'}</button>
      <button type="button" class="link danger" onclick={remove}>Sil</button>
      <button type="button" class="link" onclick={app.notes.close}>Kapat</button>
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
    --paper: var(--card);
    position: fixed;
    z-index: 21;
    top: 50%;
    left: 50%;
    transform: translate(-50%, -50%);
    width: min(720px, calc(100% - 24px));
    height: min(560px, calc(100% - 48px));
    display: flex;
    flex-direction: column;
    gap: 8px;
    padding: 14px 16px;
    border: 1px solid color-mix(in srgb, var(--text) 18%, transparent);
    border-top: 4px solid color-mix(in srgb, var(--text) 30%, transparent);
    border-radius: var(--radius);
    background: var(--paper);
    box-sizing: border-box;
  }
  .sheet.color-accent {
    border-top-color: var(--accent);
  }
  .sheet.color-warn {
    border-top-color: var(--warn);
  }
  .sheet.color-ok {
    border-top-color: var(--ok);
  }
  input,
  textarea {
    border: 0;
    background: transparent;
    color: var(--text);
    font: inherit;
    outline: none;
  }
  .title {
    font-size: 20px;
    font-weight: 600;
    padding: 2px 0;
    border-bottom: 1px solid color-mix(in srgb, var(--text) 12%, transparent);
  }
  .body {
    flex: 1;
    resize: none;
    font-size: 15px;
    line-height: 1.5;
  }
  footer {
    display: flex;
    align-items: center;
    gap: 8px;
  }
  .spacer {
    flex: 1;
  }
  .swatch {
    width: 18px;
    height: 18px;
    padding: 0;
    border: 2px solid transparent;
    border-radius: 50%;
    background: color-mix(in srgb, var(--text) 35%, transparent);
    cursor: pointer;
  }
  .swatch.color-accent {
    background: var(--accent);
  }
  .swatch.color-warn {
    background: var(--warn);
  }
  .swatch.color-ok {
    background: var(--ok);
  }
  .swatch.on {
    border-color: var(--text);
  }
  .muted {
    color: var(--muted);
    font-size: 12px;
  }
  .link {
    padding: 0;
    border: 0;
    background: none;
    color: var(--accent);
    font: inherit;
    cursor: pointer;
  }
  .danger {
    color: var(--muted);
  }
</style>
