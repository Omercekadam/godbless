<script lang="ts">
  import { keyboardFocus } from '../lib/actions/keyboard'
  import { clampToViewport } from '../lib/layout/clamp'
  import type { AppState } from '../lib/state/app.svelte'

  // Kart sag tik menusu: oncelik ve erteleme (spec 6.5, 6.7).
  let { app, cardKey, x, y, onClose }: { app: AppState; cardKey: string; x: number; y: number; onClose: () => void } =
    $props()

  let custom = $state(false)
  let customTime = $state('')

  const evening = $derived(`${String(app.state.settings.eveningHour).padStart(2, '0')}:00`)

  function act(fn: () => void) {
    fn()
    onClose()
  }

  // Menu boyutu degisince (ozel saat formu acilinca) yeniden kistirilir (inceleme M7).
  let menuEl = $state<HTMLDivElement>()
  let pos = $state({ left: 0, top: 0 })
  $effect(() => {
    pos = { left: x, top: y }
    const el = menuEl
    if (!el) return
    const place = () => {
      const r = el.getBoundingClientRect()
      pos = clampToViewport(x, y, r.width, r.height, window.innerWidth, window.innerHeight)
    }
    place()
    if (typeof ResizeObserver === 'undefined') return
    const ro = new ResizeObserver(place)
    ro.observe(el)
    return () => ro.disconnect()
  })
</script>

<div class="backdrop" role="presentation" onclick={onClose} oncontextmenu={(e) => (e.preventDefault(), onClose())}></div>
<div class="menu" role="menu" bind:this={menuEl} style:left="{pos.left}px" style:top="{pos.top}px">
  <button role="menuitem" onclick={() => act(() => app.setPriority(cardKey, 'important'))}>Önemli yap</button>
  <button role="menuitem" onclick={() => act(() => app.setPriority(cardKey, 'silent'))}>Sessize al</button>
  <button role="menuitem" onclick={() => act(() => app.setPriority(cardKey, 'normal'))}>Normale döndür</button>
  <button role="menuitem" onclick={() => act(() => app.cardToTask(cardKey))}>Göreve çevir</button>
  <div class="sep"></div>
  <span class="label">Ertele</span>
  <button role="menuitem" onclick={() => act(() => app.snooze(cardKey, '15m'))}>15 dk</button>
  <button role="menuitem" onclick={() => act(() => app.snooze(cardKey, '1h'))}>1 saat</button>
  <button role="menuitem" onclick={() => act(() => app.snooze(cardKey, 'evening'))}>Akşam ({evening})</button>
  {#if custom}
    <form
      class="custom"
      onsubmit={(e) => {
        e.preventDefault()
        if (customTime) act(() => app.snooze(cardKey, { at: customTime }))
      }}
    >
      <input type="time" aria-label="Özel saat" bind:value={customTime} use:keyboardFocus={app.keyboard} />
      <button type="submit">Ertele</button>
    </form>
  {:else}
    <button role="menuitem" onclick={() => (custom = true)}>Özel saat…</button>
  {/if}
  <div class="sep"></div>
  <button role="menuitem" onclick={() => act(() => app.dismissCard(cardKey))}>Kapat</button>
</div>

<style>
  .backdrop {
    position: fixed;
    inset: 0;
    z-index: 10;
  }
  .menu {
    position: fixed;
    z-index: 11;
    display: flex;
    flex-direction: column;
    min-width: 180px;
    padding: 4px;
    border-radius: var(--radius);
    background: var(--card);
    border: 1px solid color-mix(in srgb, var(--text) 15%, transparent);
  }
  .menu button {
    padding: 6px 10px;
    border: 0;
    border-radius: 6px;
    background: transparent;
    color: var(--text);
    font: inherit;
    text-align: left;
    cursor: pointer;
  }
  .menu button:hover {
    background: color-mix(in srgb, var(--text) 8%, transparent);
  }
  .sep {
    height: 1px;
    margin: 4px 6px;
    background: color-mix(in srgb, var(--text) 12%, transparent);
  }
  .label {
    padding: 2px 10px;
    color: var(--muted);
    font-size: 11px;
    letter-spacing: var(--label-spacing);
  }
  .custom {
    display: flex;
    gap: 6px;
    padding: 4px 6px;
  }
  .custom input {
    flex: 1;
    min-width: 0;
    background: var(--bg);
    color: var(--text);
    border: 1px solid color-mix(in srgb, var(--text) 20%, transparent);
    border-radius: 6px;
    font: inherit;
  }
</style>
