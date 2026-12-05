<script lang="ts">
  import { keyboardFocus } from '../lib/actions/keyboard'
  import { activeProfile } from '../lib/profiles/profiles'
  import type { AppState } from '../lib/state/app.svelte'

  // Ilk acilis (spec 6.5): anahtar kelimeler, ekran kontrolu, Windows ile baslama onayi.
  let { app }: { app: AppState } = $props()

  let keywords = $state('')
  let autostart = $state(true)

  const screen = $derived(app.state.screens.find((s) => s.id === activeProfile(app.state.profiles!).screenId))

  function finish() {
    const list = keywords
      .split(',')
      .map((k) => k.trim())
      .filter(Boolean)
    app.finishFirstRun(list, autostart)
  }
</script>

<div class="overlay">
  <div class="dialog">
    <h2>godbless'e hoş geldin</h2>

    <label class="field">
      <span>Anahtar kelimeler</span>
      <input
        type="text"
        aria-label="Anahtar kelimeler"
        placeholder="Ömer, @Ömer"
        bind:value={keywords}
        use:keyboardFocus={app.keyboard}
      />
      <small>Bir mesajda bunlardan biri geçerse o sohbet en üste çıkar. Virgülle ayır.</small>
    </label>

    <div class="field">
      <span>Ekran</span>
      <p class="muted">
        {#if screen}Panel şu an Ekran {screen.index} ({screen.bounds.width}×{screen.bounds.height}) üzerinde.{:else}Panelin ekranı bulunamadı.{/if}
      </p>
      <button type="button" class="link" onclick={app.identify}>Ekranları tanı</button>
    </div>

    <label class="check">
      <input type="checkbox" bind:checked={autostart} />
      <span>Windows açılınca başlat</span>
    </label>

    <button type="button" class="primary" onclick={finish}>Bitir</button>
  </div>
</div>

<style>
  .overlay {
    position: fixed;
    inset: 0;
    z-index: 20;
    display: flex;
    align-items: center;
    justify-content: center;
    padding: 12px;
    background: color-mix(in srgb, var(--bg) 85%, transparent);
  }
  .dialog {
    display: flex;
    flex-direction: column;
    gap: 14px;
    width: 100%;
    max-width: 420px;
    padding: 16px;
    border-radius: var(--radius);
    background: var(--card);
  }
  h2 {
    margin: 0;
    font-size: 17px;
    font-weight: 600;
  }
  .field {
    display: flex;
    flex-direction: column;
    gap: 4px;
  }
  .field > span {
    color: var(--muted);
    font-size: 11px;
    letter-spacing: var(--label-spacing);
  }
  input[type='text'] {
    padding: 6px 8px;
    border: 1px solid color-mix(in srgb, var(--text) 20%, transparent);
    border-radius: 6px;
    background: var(--bg);
    color: var(--text);
    font: inherit;
  }
  small,
  .muted {
    margin: 0;
    color: var(--muted);
  }
  .check {
    display: flex;
    align-items: center;
    gap: 8px;
  }
  button {
    font: inherit;
    cursor: pointer;
  }
  .link {
    align-self: flex-start;
    padding: 0;
    border: 0;
    background: transparent;
    color: var(--accent);
  }
  .primary {
    align-self: flex-end;
    padding: 6px 16px;
    border: 0;
    border-radius: 6px;
    background: var(--accent);
    color: var(--bg);
    font-weight: 600;
  }
</style>
