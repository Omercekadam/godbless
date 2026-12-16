<script lang="ts">
  import type { AppState } from '../lib/state/app.svelte'

  // Ozel arka plan (CarPlay/Cam temalari): gorseli cekirdek Windows seciciyle sectirir, kucultup kopyalar.
  // Arayuz yol gormez; burada yalnizca goster/gizle ve karartma degisir. Cam temasinda kartlar buzlu cam olur.
  let { app }: { app: AppState } = $props()

  const has = $derived(app.state.background !== null)
  const s = $derived(app.state.settings)
</script>

<div class="bg-editor">
  <div class="row">
    <button type="button" class="link" onclick={app.pickBackground}>Arka plan görseli seç…</button>
    {#if has}
      <button type="button" class="link danger" onclick={app.clearBackground}>Kaldır</button>
      <label><input type="checkbox" checked={s.backgroundOn} onchange={(e) => app.setBackground({ backgroundOn: e.currentTarget.checked })} /> Göster</label>
    {/if}
  </div>
  {#if has}
    <label class="row">
      Karartma
      <input
        type="range"
        min="0"
        max="70"
        step="5"
        aria-label="Karartma"
        value={s.backgroundDim}
        oninput={(e) => app.setBackground({ backgroundDim: Number(e.currentTarget.value) })}
      />
      <span class="num">%{s.backgroundDim}</span>
    </label>
    {#if s.skeleton === 'cam' && s.backgroundOn}
      <label class="row">
        Cam saydamlığı
        <input
          type="range"
          min="0"
          max="100"
          step="5"
          aria-label="Cam saydamlığı"
          value={s.glassClarity}
          oninput={(e) => app.setBackground({ glassClarity: Number(e.currentTarget.value) })}
        />
        <span class="num">%{s.glassClarity}</span>
      </label>
    {/if}
  {/if}
  <p class="muted">JPG, PNG ya da BMP (en fazla 30 MB). Görsel küçültülüp uygulamaya kopyalanır; en iyi Cam temasında görünür.</p>
</div>

<style>
  .bg-editor {
    display: flex;
    flex-direction: column;
    gap: 6px;
    margin-top: 8px;
  }
  .row {
    display: flex;
    align-items: center;
    flex-wrap: wrap;
    gap: 10px;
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
  .muted {
    margin: 0;
    color: var(--muted);
    font-size: 12px;
  }
</style>
