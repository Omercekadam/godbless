<script lang="ts">
  import type { ModuleSize } from '../lib/profiles/profiles'
  import type { AppState } from '../lib/state/app.svelte'

  // Fotograf: secilen gorseller sirayla gecer. Bellekte yalnizca gorunen gorsel tutulur; digeri gerekince istenir.
  let { app, size, layout }: { app: AppState; size: ModuleSize; layout: 'strip' | 'full' } = $props()

  const STRIP_HEIGHT: Record<ModuleSize, number> = { s: 90, m: 150, l: 260 }
  const MINUTES = [1, 5, 15, 60, 0]
  const ids = $derived(app.state.photos.ids)
  const minutes = $derived(app.state.settings.photoMinutes)
  const index = $derived(Math.max(0, ids.indexOf(app.state.settings.photoId)))
  const id = $derived(ids[index] ?? null)
  const url = $derived(app.state.photos.shown?.url ?? null)

  $effect(() => {
    if (id) app.photos.load(id)
  })

  function go(step: number) {
    if (ids.length > 1) app.updateSettings({ photoId: ids[(index + step + ids.length) % ids.length] })
  }

  // Elle gecince sure bastan baslar (id degisir, zamanlayici yeniden kurulur).
  $effect(() => {
    if (!id || minutes === 0 || ids.length < 2) return
    const t = setTimeout(() => go(1), minutes * 60_000)
    return () => clearTimeout(t)
  })

  const nextMinutes = () => MINUTES[(MINUTES.indexOf(minutes) + 1) % MINUTES.length]
  const label = (m: number) => (m === 0 ? 'Sabit' : `${m} dk`)
</script>

<section class="module" style:min-height={layout === 'strip' ? `${STRIP_HEIGHT[size]}px` : undefined}>
  {#if ids.length === 0}
    <button type="button" class="empty" onclick={app.photos.pick}>Fotoğraf ekle…</button>
  {:else}
    {#key url}
      {#if url}<img src={url} alt="" draggable="false" />{/if}
    {/key}
    <div class="tools">
      {#if ids.length > 1}
        <button type="button" aria-label="Önceki fotoğraf" onclick={() => go(-1)}>‹</button>
        <button type="button" aria-label="Sonraki fotoğraf" onclick={() => go(1)}>›</button>
        <button type="button" class="num" title="Değişme süresi" aria-label="Değişme süresi: {label(minutes)}" onclick={() => app.updateSettings({ photoMinutes: nextMinutes() })}>{label(minutes)}</button>
      {/if}
      <span class="space"></span>
      <button type="button" aria-label="Fotoğraf ekle" title="Fotoğraf ekle" onclick={app.photos.pick}>+</button>
      <button type="button" aria-label="Bu fotoğrafı karttan kaldır" title="Karttan kaldır (asıl dosya silinmez)" onclick={() => id && app.photos.remove(id)}>×</button>
    </div>
  {/if}
</section>

<style>
  .module {
    position: relative;
    overflow: hidden;
    flex: 1;
    min-height: 120px;
    height: 100%;
    border-radius: inherit;
  }
  img {
    position: absolute;
    inset: 0;
    width: 100%;
    height: 100%;
    object-fit: cover;
    animation: appear 0.6s ease;
  }
  @keyframes appear {
    from {
      opacity: 0;
    }
  }
  @media (prefers-reduced-motion: reduce) {
    img {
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
  .module:hover .tools,
  .tools:focus-within {
    opacity: 1;
  }
  .tools button {
    padding: 0 8px;
  }
  .space {
    flex: 1;
  }
</style>
