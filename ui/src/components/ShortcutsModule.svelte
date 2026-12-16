<script lang="ts">
  import type { ShortcutKind, ShortcutView } from '../lib/bridge/types'
  import type { ModuleSize } from '../lib/profiles/profiles'
  import type { AppState } from '../lib/state/app.svelte'

  // Kisayol paneli (spec 7, Faz 3): dugme izgarasi, yalnizca tam duzende. Dugme kisayolu kimlikle calistirir;
  // yol ya da komut arayuze hic gelmez. Ekleme/duzenleme Ayarlar'da.
  let { app, size, layout }: { app: AppState; size: ModuleSize; layout: 'strip' | 'full' } = $props()

  const ICONS: Record<ShortcutKind, string> = { app: '▣', folder: '▤', script: '›_', site: '◍', action: '⏻', startApp: '▣', group: '▦' }
  // CarPlay ve Cam temalarinda CarPlay ana ekrani gibi: yuvarlak kare simge, altinda ad.
  // Simge onceligi: ozel simge > uygulama logosu > sembol.
  const tiles = $derived(app.state.settings.skeleton === 'carplay' || app.state.settings.skeleton === 'cam')
  const iconOf = (s: ShortcutView) => s.icon ?? app.state.icons[`shortcut:${s.id}`] ?? null
  const KINDS: Record<ShortcutKind, string> = {
    app: 'Uygulama',
    folder: 'Klasör',
    script: 'Betik',
    site: 'Site',
    action: 'Eylem',
    startApp: 'Uygulama',
    group: 'Grup',
  }
</script>

{#if layout === 'full'}
  <section class="module" class:small={size === 's'} class:large={size === 'l'}>
    {#each app.state.shortcuts as s (s.id)}
      {@const icon = iconOf(s)}
      <button
        type="button"
        class="key"
        class:tile={tiles}
        title="{KINDS[s.kind]}{s.detail ? ` · ${s.detail}` : ''}"
        onclick={() => app.shortcuts.run(s.id)}
      >
        <span class="glyph kind-{s.kind}" class:has-img={icon !== null} aria-hidden="true">
          {#if icon}<img src={icon} alt="" class:custom={!!s.icon} />{:else}{ICONS[s.kind]}{/if}
        </span>
        <span class="name">{s.name}</span>
      </button>
    {:else}
      <p class="muted">
        Kısayol yok.
        <button type="button" class="link" onclick={() => (app.state.view = 'settings')}>Ayarlar'dan ekle</button>
      </p>
    {/each}
  </section>
{/if}

<style>
  .module {
    display: grid;
    grid-template-columns: repeat(auto-fill, minmax(96px, 1fr));
    gap: 6px;
    padding: 8px;
    align-content: start;
    min-height: 0;
    overflow-y: auto;
  }
  .module.small {
    grid-template-columns: repeat(auto-fill, minmax(78px, 1fr));
  }
  .module.large {
    grid-template-columns: repeat(auto-fill, minmax(130px, 1fr));
  }
  .key {
    display: flex;
    flex-direction: column;
    align-items: center;
    justify-content: center;
    gap: 4px;
    min-height: 58px;
    padding: 6px;
    border: 1px solid color-mix(in srgb, var(--text) 14%, transparent);
    border-radius: calc(var(--radius) * 0.7);
    background: color-mix(in srgb, var(--text) 5%, var(--card));
    color: var(--text);
    font: inherit;
    cursor: pointer;
  }
  .key:hover {
    border-color: var(--accent);
  }
  .key:active {
    background: color-mix(in srgb, var(--accent) 18%, var(--card));
  }
  .glyph {
    display: inline-flex;
    align-items: center;
    justify-content: center;
    color: var(--muted);
    font-family: var(--font-num);
    font-size: 15px;
  }
  .glyph img {
    width: 20px;
    height: 20px;
    object-fit: contain;
  }
  .module:has(.tile) {
    grid-template-columns: repeat(auto-fill, minmax(84px, 1fr));
    gap: 10px;
  }
  .key.tile {
    gap: 6px;
    min-height: 0;
    padding: 6px 2px;
    border: 0;
    background: none;
  }
  .key.tile:active {
    background: none;
    opacity: 0.7;
  }
  .tile .glyph {
    width: 56px;
    height: 56px;
    border-radius: 14px;
    background: color-mix(in srgb, var(--accent) 70%, #000);
    color: #fff;
    font-size: 24px;
    overflow: hidden;
  }
  .module.small:has(.tile) {
    grid-template-columns: repeat(auto-fill, minmax(62px, 1fr));
    gap: 4px;
  }
  .module.large:has(.tile) {
    grid-template-columns: repeat(auto-fill, minmax(112px, 1fr));
    gap: 14px;
  }
  .small .tile .glyph {
    width: 40px;
    height: 40px;
    border-radius: 10px;
    font-size: 18px;
  }
  .large .tile .glyph {
    width: 80px;
    height: 80px;
    border-radius: 20px;
    font-size: 34px;
  }
  .tile .glyph.kind-site {
    background: color-mix(in srgb, var(--important) 75%, #000);
  }
  .tile .glyph.kind-folder {
    background: color-mix(in srgb, var(--warn) 70%, #000);
  }
  .tile .glyph.kind-action,
  .tile .glyph.kind-script {
    background: color-mix(in srgb, var(--text) 22%, #000);
  }
  .tile .glyph.kind-group {
    background: color-mix(in srgb, var(--ok) 65%, #000);
  }
  .tile .glyph.has-img {
    background: color-mix(in srgb, var(--text) 10%, transparent);
  }
  .tile .glyph img {
    width: 100%;
    height: 100%;
    object-fit: cover;
  }
  /* Ozel simge orani korunur (kirpilmaz); uygulama logolari kareyi doldurur. */
  .tile .glyph img.custom {
    width: 80%;
    height: 80%;
    object-fit: contain;
  }
  .tile .name {
    font-size: 12px;
  }
  .name {
    max-width: 100%;
    overflow: hidden;
    text-overflow: ellipsis;
    white-space: nowrap;
    font-size: 13px;
  }
  .muted {
    grid-column: 1 / -1;
    margin: 0;
    color: var(--muted);
    font-size: 13px;
  }
  .link {
    padding: 0;
    border: 0;
    background: none;
    color: var(--accent);
    font: inherit;
    cursor: pointer;
  }
</style>
