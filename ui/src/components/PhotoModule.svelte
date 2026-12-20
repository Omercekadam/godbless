<script lang="ts">
  import { untrack } from 'svelte'
  import { CENTER, frameStyle } from '../lib/photos/frame'
  import { orderIds } from '../lib/photos/order'
  import PhotoEditor from './PhotoEditor.svelte'
  import PhotoFramer from './PhotoFramer.svelte'
  import type { ModuleSize } from '../lib/profiles/profiles'
  import type { AppState } from '../lib/state/app.svelte'

  // Fotograf: secilen gorseller sirayla gecer. Bellekte yalnizca gorunen gorsel tutulur; digeri gerekince istenir.
  // Ekleme, kaldirma, sira, konum ve sure kalem dugmesinin actigi pencerededir (PhotoEditor).
  let { app, size, layout }: { app: AppState; size: ModuleSize; layout: 'strip' | 'full' } = $props()

  const STRIP_HEIGHT: Record<ModuleSize, number> = { s: 90, m: 150, l: 260 }
  const FADE = 1400
  const ids = $derived(orderIds(app.state.photos.ids, app.state.settings.photoOrder))
  const minutes = $derived(app.state.settings.photoMinutes)
  const index = $derived(Math.max(0, ids.indexOf(app.state.settings.photoId)))
  const id = $derived(ids[index] ?? null)
  const shown = $derived(app.state.photos.shown)
  const frame = $derived((shown && app.state.settings.photoFrames[shown.id]) || CENTER)
  const framing = $derived(app.state.photos.framing)
  let editing = $state(false)
  let width = $state(0)
  let height = $state(0)

  $effect(() => {
    if (id) app.photos.load(id)
  })

  function go(step: number) {
    if (ids.length > 1) app.updateSettings({ photoId: ids[(index + step + ids.length) % ids.length] })
  }

  // Elle gecince sure bastan baslar (id degisir, zamanlayici yeniden kurulur).
  $effect(() => {
    if (!id || minutes === 0 || ids.length < 2 || framing.length > 0 || editing) return
    const t = setTimeout(() => go(1), minutes * 60_000)
    return () => clearTimeout(t)
  })

  // Yumusak gecis: yeni gorsel cozulmeden baslamaz ve eskisinin ustunde belirir; arada bos kare gorunmez.
  type Layer = { key: number; id: string; url: string }
  let layers = $state.raw<Layer[]>([])
  let count = 0
  $effect(() => {
    const next = shown
    if (ids.length === 0) layers = []
    const top = untrack(() => layers.at(-1))
    if (!next || (top?.id === next.id && top.url === next.url)) return
    let alive = true
    const put = () => {
      if (alive) layers = [...untrack(() => layers).slice(-1), { key: count++, id: next.id, url: next.url }]
    }
    const image = new Image()
    image.src = next.url
    if (typeof image.decode === 'function') void image.decode().catch(() => {}).then(put)
    else put()
    return () => {
      alive = false
    }
  })
  // Eskisi ancak yenisi tam belirince kalkar (sure degil animasyon belirler: pencere uyurken animasyon durabilir).
  const settled = (key: number) => {
    if (layers.at(-1)?.key === key) layers = layers.slice(-1)
  }
</script>

<section class="module" bind:clientWidth={width} bind:clientHeight={height} style:min-height={layout === 'strip' ? `${STRIP_HEIGHT[size]}px` : undefined}>
  {#if ids.length === 0}
    <button type="button" class="empty" onclick={app.photos.pick}>Fotoğraf ekle…</button>
  {:else}
    {#each layers as l (l.key)}
      <div class="layer" style:animation-duration="{FADE}ms" onanimationend={() => settled(l.key)}>
        <img src={l.url} alt="" draggable="false" style={frameStyle(app.state.settings.photoFrames[l.id] ?? CENTER)} />
      </div>
    {/each}
    {#if ids.length > 1}
      <div class="tools">
        <button type="button" aria-label="Önceki fotoğraf" onclick={() => go(-1)}>‹</button>
        <button type="button" aria-label="Sonraki fotoğraf" onclick={() => go(1)}>›</button>
        <span class="num">{index + 1} / {ids.length}</span>
      </div>
    {/if}
    <button type="button" class="edit" aria-label="Fotoğrafları düzenle" title="Fotoğrafları düzenle" onclick={() => (editing = true)}>
      <svg viewBox="0 0 16 16" aria-hidden="true"><path d="M3 11.5V13h1.5l7-7L10 4.5l-7 7zM11 3.5l1.5 1.5 1-1L12 2.5l-1 1z" /></svg>
    </button>
  {/if}
</section>

{#if editing}<PhotoEditor {app} {ids} current={id} onclose={() => (editing = false)} />{/if}

{#if shown && framing[0] === shown.id && height > 0}
  {#key shown.id}
    <PhotoFramer url={shown.url} box={width / height} {frame} left={framing.length - 1} onsave={(f) => app.photos.framed(shown.id, f)} oncancel={() => app.photos.framed(shown.id, null)} onskip={app.photos.skipFraming} />
  {/key}
{/if}

<style>
  .module {
    position: relative;
    overflow: hidden;
    flex: 1;
    min-height: 120px;
    height: 100%;
    border-radius: inherit;
  }
  .layer {
    position: absolute;
    inset: 0;
    overflow: hidden;
    animation: appear ease-in-out both;
  }
  img {
    width: 100%;
    height: 100%;
    object-fit: cover;
  }
  @keyframes appear {
    from {
      opacity: 0;
      transform: scale(1.04);
    }
  }
  @media (prefers-reduced-motion: reduce) {
    .layer {
      animation: none;
    }
  }
  button {
    border: 0;
    background: transparent;
    color: inherit;
    font: inherit;
    cursor: pointer;
  }
  .empty {
    position: absolute;
    inset: 0;
    width: 100%;
    color: var(--muted);
  }
  .empty:hover {
    color: var(--accent);
  }
  .tools {
    position: absolute;
    right: 0;
    bottom: 0;
    left: 0;
    display: flex;
    gap: 4px;
    padding: 18px 10px 6px;
    background: linear-gradient(transparent, rgb(0 0 0 / 0.6));
    color: #fff;
    opacity: 0;
    transition: opacity 0.15s ease;
  }
  .edit {
    position: absolute;
    top: 8px;
    right: 8px;
    display: grid;
    place-items: center;
    width: 28px;
    height: 28px;
    padding: 0;
    border-radius: 50%;
    background: rgb(0 0 0 / 0.55);
    color: #fff;
    opacity: 0;
    transition: opacity 0.15s ease;
  }
  .edit svg {
    width: 15px;
    height: 15px;
    fill: currentColor;
  }
  .edit:hover {
    background: rgb(0 0 0 / 0.8);
  }
  .module:hover .tools,
  .module:hover .edit,
  .edit:focus-visible,
  .tools:focus-within {
    opacity: 1;
  }
  .tools button {
    padding: 0 8px;
  }
  .num {
    margin-left: auto;
    font-size: 12px;
  }
</style>
