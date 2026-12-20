<script lang="ts">
  import { onDestroy } from 'svelte'
  import { flip } from 'svelte/animate'
  import { dropIndex, MAX_PHOTOS } from '../lib/photos/order'
  import type { AppState } from '../lib/state/app.svelte'

  // Fotograf duzenleme penceresi: onizlemeler sirayla durur; surukleyince sira degisir, tiklayinca karta gelir.
  // Konumlama penceresi (PhotoFramer) bunun ustunde acilir; o acikken Esc yalnizca onu kapatir.
  let { app, ids, current, onclose }: { app: AppState; ids: string[]; current: string | null; onclose: () => void } = $props()

  const DRAG = 'application/x-godbless-photo'
  const MINUTES = [1, 5, 15, 60, 0]
  const thumbs = $derived(app.state.photoThumbs)
  const full = $derived(ids.length >= MAX_PHOTOS)
  let dragId = $state<string | null>(null)
  let over = $state<{ id: string; after: boolean } | null>(null)
  // Kaldirmak iki tik ister: konumu ve sirasi da gider.
  let removing = $state<string | null>(null)

  $effect(() => app.photos.loadThumbs(ids))
  onDestroy(() => app.photos.dropThumbs())

  function aim(e: DragEvent, id: string) {
    if (!dragId) return
    e.preventDefault()
    e.stopPropagation()
    const r = (e.currentTarget as HTMLElement).getBoundingClientRect()
    const after = e.clientX > r.left + r.width / 2
    if (over?.id !== id || over.after !== after) over = { id, after }
  }
  function drop(e: DragEvent) {
    if (!dragId) return
    e.preventDefault()
    e.stopPropagation()
    if (over && over.id !== dragId) app.photos.move(dragId, dropIndex(ids, dragId, over.id, over.after))
    dragId = over = null
  }
  function remove(id: string) {
    if (removing !== id) {
      removing = id
      return
    }
    removing = null
    app.photos.remove(id)
  }
</script>

<svelte:window onkeydown={(e) => e.key === 'Escape' && app.state.photos.framing.length === 0 && onclose()} />

<div class="backdrop" role="presentation" onclick={onclose}></div>
<div class="sheet" role="dialog" aria-label="Fotoğrafları düzenle">
  <header>
    <h2>Fotoğraflar</h2>
    <span class="muted num" title="En fazla {MAX_PHOTOS} fotoğraf">{ids.length} / {MAX_PHOTOS}</span>
    <span class="space"></span>
    <button type="button" class="pill main" disabled={full} title={full ? 'Yer kalmadı; önce birkaçını kaldır' : 'Birden fazla seçebilirsin'} onclick={app.photos.pick}>+ Fotoğraf ekle</button>
    <button type="button" class="pill" onclick={onclose}>Kapat</button>
  </header>
  <div class="row" role="group" aria-label="Değişme süresi">
    <span class="muted">Değişme süresi</span>
    {#each MINUTES as m (m)}
      <button type="button" class="pill" class:on={app.state.settings.photoMinutes === m} aria-pressed={app.state.settings.photoMinutes === m} onclick={() => app.updateSettings({ photoMinutes: m })}>{m === 0 ? 'Sabit' : `${m} dk`}</button>
    {/each}
  </div>
  {#if ids.length === 0}
    <p class="muted none">Henüz fotoğraf yok.</p>
  {:else}
    <ul class="grid">
      {#each ids as id, i (id)}
        <li
          class="tile"
          class:current={id === current}
          class:dragging={dragId === id}
          class:before={over?.id === id && dragId !== id && !over.after}
          class:after={over?.id === id && dragId !== id && over.after}
          draggable="true"
          animate:flip={{ duration: 220 }}
          ondragstart={(e) => {
            e.stopPropagation()
            e.dataTransfer?.setData(DRAG, id)
            dragId = id
            removing = null
          }}
          ondragover={(e) => aim(e, id)}
          ondrop={drop}
          ondragend={() => (dragId = over = null)}
          onmouseleave={() => removing === id && (removing = null)}
        >
          <button type="button" class="thumb" aria-label="{i + 1}. fotoğrafı kartta göster" title="Kartta göster" onclick={() => app.photos.show(id)}>
            {#if thumbs[id]}<img src={thumbs[id]} alt="" draggable="false" />{/if}
          </button>
          <span class="badge num">{i + 1}{id === current ? ' · Kartta' : ''}</span>
          <div class="actions">
            <button type="button" aria-label="{i + 1}. fotoğrafı öne al" title="Öne al" disabled={i === 0} onclick={() => app.photos.move(id, i - 1)}>‹</button>
            <button type="button" aria-label="{i + 1}. fotoğrafı arkaya al" title="Arkaya al" disabled={i === ids.length - 1} onclick={() => app.photos.move(id, i + 1)}>›</button>
            <button type="button" aria-label="{i + 1}. fotoğrafı konumla" title="Konumla: kartta hangi kısmı görünsün" onclick={() => app.photos.frame(id)}>⛶</button>
            <button type="button" class:sure={removing === id} aria-label="{i + 1}. fotoğrafı kaldır" title="Karttan kaldır (asıl dosya silinmez)" onclick={() => remove(id)}>{removing === id ? 'Kaldır?' : '×'}</button>
          </div>
        </li>
      {/each}
    </ul>
    <p class="muted hint">Sürükleyerek sırala, tıklayınca kartta görünür.</p>
  {/if}
</div>

<style>
  .backdrop {
    position: fixed;
    inset: 0;
    z-index: 18;
    background: rgb(0 0 0 / 0.6);
  }
  .sheet {
    position: fixed;
    z-index: 19;
    top: 50%;
    left: 50%;
    display: flex;
    flex-direction: column;
    gap: 12px;
    width: min(1040px, calc(100% - 24px));
    max-height: calc(100% - 48px);
    box-sizing: border-box;
    padding: 16px 18px;
    border: 1px solid color-mix(in srgb, var(--text) 18%, transparent);
    border-radius: var(--radius);
    background: color-mix(in srgb, var(--bg) 88%, #000);
    font-size: 13px;
    transform: translate(-50%, -50%);
  }
  header,
  .row {
    display: flex;
    flex-wrap: wrap;
    align-items: center;
    gap: 8px;
  }
  h2 {
    margin: 0;
    font-size: 17px;
    font-weight: 600;
  }
  .space {
    flex: 1;
  }
  .muted {
    color: var(--muted);
  }
  .none,
  .hint {
    margin: 0;
  }
  .none {
    padding: 32px 0;
    text-align: center;
  }
  button {
    border: 0;
    background: transparent;
    color: inherit;
    font: inherit;
    cursor: pointer;
  }
  .pill {
    padding: 4px 12px;
    border: 1px solid color-mix(in srgb, var(--text) 20%, transparent);
    border-radius: 999px;
  }
  .pill:hover:not(:disabled),
  .main,
  .on {
    border-color: var(--accent);
  }
  .main,
  .on {
    color: var(--accent);
  }
  button:disabled {
    opacity: 0.35;
    cursor: default;
  }
  .grid {
    display: grid;
    grid-template-columns: repeat(auto-fill, minmax(170px, 1fr));
    gap: 12px;
    min-height: 0;
    margin: 0 -4px;
    padding: 4px;
    overflow-y: auto;
    list-style: none;
  }
  .tile {
    position: relative;
    aspect-ratio: 4 / 3;
    border-radius: 10px;
    background: color-mix(in srgb, var(--text) 8%, transparent);
    cursor: grab;
  }
  .tile.current {
    outline: 2px solid var(--accent);
  }
  .tile.dragging {
    opacity: 0.35;
  }
  /* Birakilacak yer. */
  .tile.before::before,
  .tile.after::before {
    content: '';
    position: absolute;
    top: 0;
    bottom: 0;
    width: 4px;
    border-radius: 2px;
    background: var(--accent);
  }
  .tile.before::before {
    left: -8px;
  }
  .tile.after::before {
    right: -8px;
  }
  .thumb {
    position: absolute;
    inset: 0;
    width: 100%;
    padding: 0;
    overflow: hidden;
    border-radius: inherit;
    cursor: inherit;
  }
  .thumb img {
    display: block;
    width: 100%;
    height: 100%;
    object-fit: cover;
  }
  .badge {
    position: absolute;
    top: 6px;
    left: 6px;
    padding: 1px 8px;
    border-radius: 999px;
    background: rgb(0 0 0 / 0.65);
    color: #fff;
    font-size: 11px;
    pointer-events: none;
  }
  .actions {
    position: absolute;
    right: 0;
    bottom: 0;
    left: 0;
    display: flex;
    justify-content: space-between;
    padding: 18px 6px 5px;
    border-radius: 0 0 10px 10px;
    background: linear-gradient(transparent, rgb(0 0 0 / 0.75));
    color: #fff;
    opacity: 0;
    transition: opacity 0.15s ease;
  }
  .tile:hover .actions,
  .actions:focus-within {
    opacity: 1;
  }
  .actions button {
    min-width: 28px;
    height: 24px;
    padding: 0 6px;
    border-radius: 6px;
  }
  .actions button:hover:not(:disabled) {
    background: rgb(255 255 255 / 0.22);
  }
  .actions .sure,
  .actions .sure:hover:not(:disabled) {
    background: #c0392b;
  }
</style>
