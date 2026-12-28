<script lang="ts">
  import { noteTitle, notesInOrder, type CardColor, type TaskCard } from '../lib/cards/cards'
  import { hasItems, progress, toggleItem } from '../lib/cards/checklist'
  import { flip } from 'svelte/animate'
  import type { ModuleSize } from '../lib/profiles/profiles'
  import type { AppState } from '../lib/state/app.svelte'
  import NoteLines from './NoteLines.svelte'

  // Not duvari (Faz 4): renkli yapiskan kagitlar yan yana dizilir; tiklayinca not defteri gorunumu acilir, maddeler
  // yerinde isaretlenir. Baslik yoksa metnin ilk cumlesi baslik olur. Seritte gorunmez.
  let { app, size, layout }: { app: AppState; size: ModuleSize; layout: 'strip' | 'full' } = $props()

  const notes = $derived(notesInOrder(app.state.cards))
  const COLOR_NAMES: Record<CardColor, string> = { plain: 'düz', accent: 'mavi', warn: 'sarı', ok: 'yeşil' }
  // Basliksiz notta ilk satir baslik olarak gorunur; tek satirlik nottaki metin yine altta yazar. Ilk satiri madde olan
  // not oldugu gibi gorunur.
  const skipFirst = (n: TaskCard) => !n.title && n.text.trim().includes('\n') && !hasItems(n.text.split('\n')[0])
  // Basliksiz listenin ilk maddesi zaten altta yazar; baslik diye tekrarlanmaz.
  const untitledList = (n: TaskCard) => !n.title && hasItems(n.text.trimStart().split('\n')[0])
  const DAY = 86_400_000
  const byClaude = (n: TaskCard) => n.aiAt !== undefined && app.state.now - n.aiAt < DAY
</script>

{#if layout === 'full'}
  <section class="module" data-size={size}>
    <header>
      <span class="label">Notlar</span>
      <span class="count num">{notes.length}</span>
      <button type="button" class="add" onclick={app.notes.create}>+ Not</button>
    </header>
    <div class="wall">
      {#each notes as n (n.id)}
        {@const p = progress(n.text)}
        <div class="cell paper color-{n.color}" class:pinned={n.pinnedAt} animate:flip={{ duration: 220 }}>
          <button type="button" class="open" aria-label="{noteTitle(n)} notunu aç ({COLOR_NAMES[n.color]})" onclick={() => app.notes.open(n.id)}></button>
          {#if size === 's' || !untitledList(n)}<span class="title">{noteTitle(n)}</span>{/if}
          {#if size === 's'}
            {#if p}<span class="small num">{p.done}/{p.total}</span>{/if}
          {:else if n.text.trim()}
            <div class="body"><NoteLines text={n.text} skipFirst={skipFirst(n)} max={12} ontoggle={(i) => app.notes.update(n.id, { text: toggleItem(n.text, i) })} /></div>
          {/if}
          {#if size !== 's' && (p || byClaude(n) || (n.hiddenFromAi && app.state.settings.aiRead))}
            <div class="foot">
              {#if byClaude(n)}
                {@const undo = app.history.canUndoAi(n.id)}
                <span>{undo ? 'Claude düzenledi' : 'Claude yazdı'}</span>
                {#if undo}<button type="button" class="undo" onclick={() => app.history.undoAi(n.id)}>Geri al</button>{/if}
              {:else if n.hiddenFromAi && app.state.settings.aiRead}
                <span>Claude görmüyor</span>
              {/if}
              {#if p}<span class="small num">{p.done}/{p.total}</span>{/if}
            </div>
          {/if}
          <button type="button" class="pin" aria-label="{noteTitle(n)} notunu sabitle" aria-pressed={!!n.pinnedAt} title={n.pinnedAt ? 'Sabitlemeyi kaldır' : 'Başa sabitle'} onclick={() => app.notes.pin(n.id, !n.pinnedAt)}>
            <svg viewBox="0 0 16 16" aria-hidden="true"><path d="M5 1.5h6V3l-1 .8v3.4l2 1.8v1.5H8.7V15L8 16l-.7-1v-4.5H4V9l2-1.8V3.8L5 3z" /></svg>
          </button>
        </div>
      {:else}
        <p class="muted">Henüz not yok. "+ Not" ya da Ctrl+Alt+N.</p>
      {/each}
    </div>
  </section>
{/if}

<style>
  .module {
    display: flex;
    flex-direction: column;
    gap: 6px;
    padding: 8px;
    min-height: 0;
    height: 100%;
    box-sizing: border-box;
  }
  header {
    display: flex;
    align-items: center;
    gap: 6px;
  }
  .label {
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
    padding: 1px 8px;
    border: 1px solid color-mix(in srgb, var(--text) 18%, transparent);
    border-radius: 999px;
    background: transparent;
    color: var(--muted);
    font: inherit;
    font-size: 12px;
    cursor: pointer;
  }
  .add:hover {
    color: var(--accent);
    border-color: var(--accent);
  }
  .wall {
    display: grid;
    grid-template-columns: repeat(auto-fill, minmax(150px, 1fr));
    grid-auto-rows: 134px;
    gap: 8px;
    min-height: 0;
    overflow-y: auto;
  }
  [data-size='s'] .wall {
    grid-template-columns: repeat(auto-fill, minmax(110px, 1fr));
    grid-auto-rows: 72px;
  }
  [data-size='l'] .wall {
    grid-template-columns: repeat(auto-fill, minmax(220px, 1fr));
    grid-auto-rows: 180px;
  }
  .cell {
    position: relative;
    display: flex;
    flex-direction: column;
    gap: 3px;
    min-width: 0;
    min-height: 0;
    box-sizing: border-box;
    padding: 9px 11px;
    border-radius: calc(var(--radius) * 0.6);
    overflow: hidden;
  }
  /* Butun kagit tiklanir; kutular ve dugmeler onun ustundedir. */
  .open {
    position: absolute;
    inset: 0;
    padding: 0;
    border: 0;
    border-radius: inherit;
    background: transparent;
    cursor: pointer;
  }
  .cell:hover .open {
    box-shadow: inset 0 0 0 2px color-mix(in srgb, var(--ink) 35%, transparent);
  }
  .pin {
    position: absolute;
    top: 6px;
    right: 5px;
    display: grid;
    place-items: center;
    width: 24px;
    height: 24px;
    padding: 0;
    border: 0;
    border-radius: 50%;
    background: transparent;
    color: var(--ink);
    cursor: pointer;
    opacity: 0;
    transition: opacity 0.15s ease;
  }
  .pin svg {
    width: 13px;
    height: 13px;
    fill: currentColor;
    transform: rotate(35deg);
  }
  .pin:hover {
    background: color-mix(in srgb, var(--ink) 14%, transparent);
  }
  .cell:hover .pin,
  .pin:focus-visible,
  .pinned .pin {
    opacity: 1;
  }
  .title {
    /* Baslik sabitleme dugmesinin altina girmesin. */
    padding-right: 20px;
    font-weight: 650;
    font-size: 14px;
    overflow: hidden;
    text-overflow: ellipsis;
    white-space: nowrap;
  }
  [data-size='l'] .title {
    font-size: 16px;
  }
  .body {
    flex: 1;
    min-height: 0;
    display: flex;
    flex-direction: column;
    gap: 2px;
    overflow: hidden;
    font-size: 13px;
    pointer-events: none;
    /* Sigmayan son satir yarim kesilmesin. */
    mask-image: linear-gradient(#000 calc(100% - 12px), transparent);
  }
  .body:nth-child(2) {
    /* Baslik yoksa ilk satir sabitleme dugmesinin altina girmesin. */
    padding-right: 20px;
  }
  [data-size='l'] .body {
    gap: 4px;
    font-size: 15px;
  }
  .body :global(.check) {
    position: relative;
    pointer-events: auto;
  }
  .foot {
    display: flex;
    align-items: center;
    gap: 8px;
    font-size: 12px;
    font-weight: 550;
    pointer-events: none;
  }
  .foot .small {
    margin-left: auto;
  }
  .small {
    font-size: 12px;
    font-weight: 600;
  }
  .undo {
    position: relative;
    padding: 2px 9px;
    border: 0;
    border-radius: 6px;
    background: var(--ink);
    color: var(--paper);
    font: inherit;
    cursor: pointer;
    pointer-events: auto;
  }
  .muted {
    grid-column: 1 / -1;
    margin: 0;
    color: var(--muted);
    font-size: 13px;
  }
</style>
