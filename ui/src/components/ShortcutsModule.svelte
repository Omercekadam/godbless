<script lang="ts">
  import type { ShortcutKind } from '../lib/bridge/types'
  import type { ModuleSize } from '../lib/profiles/profiles'
  import type { AppState } from '../lib/state/app.svelte'

  // Kisayol paneli (spec 7, Faz 3): dugme izgarasi, yalnizca tam duzende. Dugme kisayolu kimlikle calistirir;
  // yol ya da komut arayuze hic gelmez. Ekleme/duzenleme Ayarlar'da.
  let { app, size, layout }: { app: AppState; size: ModuleSize; layout: 'strip' | 'full' } = $props()

  const ICONS: Record<ShortcutKind, string> = { app: '▣', folder: '▤', script: '›_', site: '◍', action: '⏻', startApp: '▣', group: '▦' }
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
  <section class="module" class:small={size === 's'}>
    {#each app.state.shortcuts as s (s.id)}
      <button type="button" class="key" title="{KINDS[s.kind]}{s.detail ? ` · ${s.detail}` : ''}" onclick={() => app.shortcuts.run(s.id)}>
        <span class="icon" aria-hidden="true">{ICONS[s.kind]}</span>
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
  .icon {
    color: var(--muted);
    font-family: var(--font-num);
    font-size: 15px;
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
