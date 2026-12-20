<script lang="ts">
  import { untrack } from 'svelte'
  import { CENTER, MAX_ZOOM, moveBy, visibleRect, zoomTo, type Frame } from '../lib/photos/frame'

  // Fotografi kartta konumlama: gorselin tamami gorunur, kartin disinda kalan yerler karartilir. Parlak cerceve
  // surukleyerek tasinir; tekerlek ya da kaydirici yakinlastirir. Esc ve disari tiklama degisikligi birakir.
  let { url, box, frame, left, onsave, oncancel, onskip }: { url: string; box: number; frame: Frame; left: number; onsave: (f: Frame) => void; oncancel: () => void; onskip: () => void } = $props()

  let draft = $state(untrack(() => frame))
  let imageW = $state(0)
  let imageH = $state(0)
  const image = $derived(imageW && imageH ? imageW / imageH : 0)
  let stage = $state<HTMLElement | null>(null)
  let from: { x: number; y: number } | null = null

  const rect = $derived(image ? visibleRect(image, box, draft) : null)
  const pct = (n: number) => `${(n * 100).toFixed(3)}%`

  function down(e: PointerEvent) {
    if (e.button !== 0) return
    e.preventDefault()
    stage?.setPointerCapture?.(e.pointerId)
    from = { x: e.clientX, y: e.clientY }
  }
  function move(e: PointerEvent) {
    if (!from || !stage) return
    draft = moveBy(image, box, draft, (e.clientX - from.x) / stage.clientWidth, (e.clientY - from.y) / stage.clientHeight)
    from = { x: e.clientX, y: e.clientY }
  }
</script>

<svelte:window onkeydown={(e) => e.key === 'Escape' && oncancel()} />

<div class="backdrop" role="presentation" onclick={oncancel}></div>
<div class="sheet" role="dialog" aria-label="Fotoğrafı konumla">
  <p class="hint">Parlak alan kartta görünür. Sürükleyip yerini seç.{#if left > 0}<span class="muted"> · {left} fotoğraf daha var</span>{/if}</p>
  <div
    class="stage"
    role="presentation"
    bind:this={stage}
    onpointerdown={down}
    onpointermove={move}
    onpointerup={() => (from = null)}
    onpointercancel={() => (from = null)}
    onwheel={(e) => {
      e.preventDefault()
      draft = zoomTo(draft, draft.zoom * (e.deltaY < 0 ? 1.08 : 1 / 1.08))
    }}
  >
    <img src={url} alt="" draggable="false" bind:naturalWidth={imageW} bind:naturalHeight={imageH} />
    {#if rect}
      <div class="mask" style:left={pct(rect.left)} style:top={pct(rect.top)} style:width={pct(rect.width)} style:height={pct(rect.height)}></div>
    {/if}
  </div>
  <footer>
    <label>
      <span>Yakınlaştır</span>
      <input type="range" min="1" max={MAX_ZOOM} step="0.01" value={draft.zoom} oninput={(e) => (draft = zoomTo(draft, Number(e.currentTarget.value)))} />
    </label>
    <button type="button" onclick={() => (draft = CENTER)}>Ortala</button>
    <span class="space"></span>
    {#if left > 0}<button type="button" title="Kalanlar ortalanır, sonra da konumlayabilirsin" onclick={onskip}>Kalanları geç</button>{/if}
    <button type="button" onclick={oncancel}>Vazgeç</button>
    <button type="button" class="main" onclick={() => onsave(draft)}>{left > 0 ? 'Sıradaki' : 'Tamam'}</button>
  </footer>
</div>

<style>
  .backdrop {
    position: fixed;
    inset: 0;
    z-index: 20;
    background: rgb(0 0 0 / 0.6);
  }
  .sheet {
    position: fixed;
    z-index: 21;
    top: 50%;
    left: 50%;
    display: flex;
    flex-direction: column;
    gap: 10px;
    width: max-content;
    max-width: calc(100% - 24px);
    box-sizing: border-box;
    padding: 14px 16px;
    border: 1px solid color-mix(in srgb, var(--text) 18%, transparent);
    border-radius: var(--radius);
    background: color-mix(in srgb, var(--bg) 88%, #000);
    transform: translate(-50%, -50%);
  }
  .hint {
    margin: 0;
    font-size: 13px;
  }
  .muted {
    color: var(--muted);
  }
  .stage {
    position: relative;
    align-self: center;
    overflow: hidden;
    border-radius: 6px;
    cursor: move;
    touch-action: none;
  }
  img {
    display: block;
    max-width: min(900px, calc(100vw - 60px));
    max-height: 66vh;
    user-select: none;
  }
  .mask {
    position: absolute;
    box-sizing: border-box;
    border: 2px solid var(--accent);
    border-radius: 8px;
    box-shadow: 0 0 0 4000px rgb(0 0 0 / 0.62);
    pointer-events: none;
  }
  footer {
    display: flex;
    flex-wrap: wrap;
    align-items: center;
    gap: 10px;
    font-size: 13px;
  }
  label {
    display: flex;
    align-items: center;
    gap: 8px;
  }
  input {
    accent-color: var(--accent);
  }
  .space {
    flex: 1;
  }
  button {
    padding: 4px 10px;
    border: 1px solid color-mix(in srgb, var(--text) 20%, transparent);
    border-radius: 999px;
    background: transparent;
    color: var(--text);
    font: inherit;
    cursor: pointer;
  }
  button:hover {
    border-color: var(--accent);
  }
  .main {
    border-color: var(--accent);
    color: var(--accent);
  }
</style>
