<script lang="ts">
  import type { Component } from 'svelte'
  import { activeProfile, type ModuleId, type ModuleSize } from '../lib/profiles/profiles'
  import type { AppState } from '../lib/state/app.svelte'
  import ClockModule from './ClockModule.svelte'
  import MediaModule from './MediaModule.svelte'
  import NotificationsModule from './NotificationsModule.svelte'
  import ProfileSwitcher from './ProfileSwitcher.svelte'

  // Panel (spec 5.1, 5.4): seritte moduller alt alta; tamda 12 sutunlu izgara (s 4, m 6, l 8 sutun; l iki satir).
  let { app }: { app: AppState } = $props()

  type ModuleProps = { app: AppState; size: ModuleSize; layout: 'strip' | 'full' }
  const MODULES: Record<ModuleId, Component<ModuleProps>> = {
    clock: ClockModule,
    notifications: NotificationsModule,
    media: MediaModule,
  }
  const SPAN: Record<ModuleSize, number> = { s: 4, m: 6, l: 8 }

  const profile = $derived(activeProfile(app.state.profiles!))
</script>

<div class="panel" class:strip={profile.layout === 'strip'} class:full={profile.layout === 'full'}>
  <header class="bar">
    {#if app.state.hidden}<span class="badge">Gizli mod</span>{/if}
    {#if app.state.restoredFromBackup}<span class="notice">Ayarlar yedekten geri yüklendi</span>{/if}
    <span class="spacer"></span>
    <ProfileSwitcher {app} />
  </header>

  <div class="modules">
    {#each profile.modules as module (module.id)}
      {@const Module = MODULES[module.id]}
      <div
        class="slot"
        class:grow={module.id === 'notifications'}
        style:grid-column={profile.layout === 'full' ? `span ${SPAN[module.size]}` : undefined}
        style:grid-row={profile.layout === 'full' && module.size === 'l' ? 'span 2' : undefined}
      >
        <Module {app} size={module.size} layout={profile.layout} />
      </div>
    {/each}
  </div>
</div>

<style>
  .panel {
    display: flex;
    flex-direction: column;
    height: 100%;
    box-sizing: border-box;
    padding: 8px;
    gap: 8px;
  }
  .bar {
    display: flex;
    align-items: center;
    gap: 8px;
    min-height: 20px;
  }
  .spacer {
    flex: 1;
  }
  .badge,
  .notice {
    color: var(--muted);
    font-size: 11px;
    letter-spacing: var(--label-spacing);
  }
  .modules {
    flex: 1;
    min-height: 0;
  }
  .strip .modules {
    display: flex;
    flex-direction: column;
    gap: 8px;
  }
  .full .modules {
    display: grid;
    grid-template-columns: repeat(12, minmax(0, 1fr));
    grid-auto-rows: minmax(120px, auto);
    grid-auto-flow: dense;
    gap: 8px;
  }
  .slot {
    display: flex;
    flex-direction: column;
    min-height: 0;
    background: var(--card);
    border: var(--border-width) solid color-mix(in srgb, var(--text) 18%, transparent);
    border-radius: var(--radius);
    overflow: hidden;
  }
  .strip .slot.grow {
    flex: 1;
  }
</style>
