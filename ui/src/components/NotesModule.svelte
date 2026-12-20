<script lang="ts">
  import { noteTitle, notesInOrder, type CardColor } from '../lib/cards/cards'
  import { flip } from 'svelte/animate'
  import type { ModuleSize } from '../lib/profiles/profiles'
  import type { AppState } from '../lib/state/app.svelte'

  // Not duvari (Faz 4): renkli yapiskan kagitlar yan yana dizilir; tiklayinca not defteri gorunumu acilir.
  // Baslik yoksa metnin ilk cumlesi baslik olur. Seritte gorunmez.
  let { app, size, layout }: { app: AppState; size: ModuleSize; layout: 'strip' | 'full' } = $props()

  const notes = $derived(notesInOrder(app.state.cards))
  const COLOR_NAMES: Record<CardColor, string> = { plain: 'düz', accent: 'mavi', warn: 'sarı', ok: 'yeşil' }
  const body = (title: string, text: string) => (title ? text : text.trim().split('\n').slice(1).join('\n') || text)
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
        <div class="cell" class:pinned={n.pinnedAt} animate:flip={{ duration: 220 }}>
          <button type="button" class="note color-{n.color}" aria-label="{noteTitle(n)} notunu aç ({COLOR_NAMES[n.color]})" onclick={() => app.notes.open(n.id)}>
            <span class="title">{noteTitle(n)}</span>
            {#if n.text.trim()}<span class="body">{body(n.title, n.text)}</span>{/if}
          </button>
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
    grid-auto-rows: 120px;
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
    min-width: 0;
    min-height: 0;
  }
  .pin {
    position: absolute;
    top: 7px;
    right: 5px;
    display: grid;
    place-items: center;
    width: 22px;
    height: 22px;
    padding: 0;
    border: 0;
    border-radius: 50%;
    background: transparent;
    color: var(--muted);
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
    background: color-mix(in srgb, var(--text) 14%, transparent);
    color: var(--text);
  }
  .cell:hover .pin,
  .pin:focus-visible,
  .pinned .pin {
    opacity: 1;
  }
  .pinned .pin {
    color: var(--accent);
  }
  /* Baslik sabitleme dugmesinin altina girmesin. */
  .cell .title {
    padding-right: 20px;
  }
  .note {
    width: 100%;
    height: 100%;
    box-sizing: border-box;
    --paper: color-mix(in srgb, var(--text) 7%, var(--card));
    display: flex;
    flex-direction: column;
    gap: 4px;
    overflow: hidden;
    padding: 8px 10px;
    border: 0;
    border-top: 3px solid color-mix(in srgb, var(--text) 25%, transparent);
    border-radius: calc(var(--radius) * 0.6);
    background: var(--paper);
    color: var(--text);
    font: inherit;
    text-align: left;
    cursor: pointer;
  }
  .note:hover {
    outline: 1px solid color-mix(in srgb, var(--accent) 50%, transparent);
  }
  .note.color-accent {
    --paper: color-mix(in srgb, var(--accent) 14%, var(--card));
    border-top-color: var(--accent);
  }
  .note.color-warn {
    --paper: color-mix(in srgb, var(--warn) 14%, var(--card));
    border-top-color: var(--warn);
  }
  .note.color-ok {
    --paper: color-mix(in srgb, var(--ok) 14%, var(--card));
    border-top-color: var(--ok);
  }
  .title {
    font-weight: 600;
    font-size: 14px;
    overflow: hidden;
    text-overflow: ellipsis;
    white-space: nowrap;
  }
  .body {
    color: var(--muted);
    font-size: 13px;
    white-space: pre-line;
    overflow: hidden;
    display: -webkit-box;
    -webkit-line-clamp: 5;
    line-clamp: 5;
    -webkit-box-orient: vertical;
  }
  .muted {
    grid-column: 1 / -1;
    margin: 0;
    color: var(--muted);
    font-size: 13px;
  }
</style>
