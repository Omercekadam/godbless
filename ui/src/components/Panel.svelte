<script lang="ts">
  import type { Component } from 'svelte'
  import { activeProfile, MODULE_NAMES, type ModuleId, type ModuleSize } from '../lib/profiles/profiles'
  import type { AppState } from '../lib/state/app.svelte'
  import AudioModule from './AudioModule.svelte'
  import CardsModule from './CardsModule.svelte'
  import ClockModule from './ClockModule.svelte'
  import MediaModule from './MediaModule.svelte'
  import NetworkModule from './NetworkModule.svelte'
  import NotificationsModule from './NotificationsModule.svelte'
  import ProfileSwitcher from './ProfileSwitcher.svelte'
  import ShortcutsModule from './ShortcutsModule.svelte'
  import SystemModule from './SystemModule.svelte'
  import TimerModule from './TimerModule.svelte'

  // Panel (spec 5.1, 5.4): seritte moduller alt alta; tamda 12 sutunlu izgara (s 4, m 6, l 8 sutun; l iki satir).
  // Duzenleme modu (spec 5.5) yalnizca normal modda: surukle-birak sira, S/M/L boyut, paneli tasima tutamagi.
  let { app }: { app: AppState } = $props()

  type ModuleProps = { app: AppState; size: ModuleSize; layout: 'strip' | 'full' }
  const MODULES: Record<ModuleId, Component<ModuleProps>> = {
    clock: ClockModule,
    notifications: NotificationsModule,
    media: MediaModule,
    system: SystemModule,
    network: NetworkModule,
    timer: TimerModule,
    cards: CardsModule,
    audio: AudioModule,
    shortcuts: ShortcutsModule,
  }
  const SPAN: Record<ModuleSize, number> = { s: 4, m: 6, l: 8 }

  const profile = $derived(activeProfile(app.state.profiles!))
  const canEdit = $derived(app.state.perfMode === 'normal')
  const editing = $derived(canEdit && app.state.editing)
  // Kartlar ve kisayollar seritte gorunmez (spec 7).
  const modules = $derived(profile.modules.filter((m) => !((m.id === 'cards' || m.id === 'shortcuts') && profile.layout === 'strip')))
  // Yayinda gostergesi (spec 2, 7.1): mikrofonu / kamerayi su an kullanan uygulamalar.
  const onAir = $derived(
    [
      app.state.privacy.microphone.length ? `Mikrofon · ${app.state.privacy.microphone.join(', ')}` : '',
      app.state.privacy.webcam.length ? `Kamera · ${app.state.privacy.webcam.join(', ')}` : '',
    ].filter(Boolean),
  )

  let dragFrom = $state<number | null>(null)

  function onDrop(to: number) {
    // Gorunen liste (seritte kartlar yok) profil listesinden farkli olabilir: sira profildeki yere cevrilir.
    if (dragFrom !== null && dragFrom !== to)
      app.reorderModules(profile.modules.indexOf(modules[dragFrom]), profile.modules.indexOf(modules[to]))
    dragFrom = null
  }
</script>

<div class="panel" class:strip={profile.layout === 'strip'} class:full={profile.layout === 'full'} class:editing>
  <header class="bar">
    {#if editing}
      <button type="button" class="handle" aria-label="Paneli taşı" onpointerdown={app.startDrag}>Paneli taşı</button>
    {/if}
    {#if app.state.hidden}<span class="badge">Gizli mod</span>{/if}
    {#if app.state.restoredFromBackup}<span class="notice">Ayarlar yedekten geri yüklendi</span>{/if}
    {#each onAir as line (line)}<span class="onair" title="Şu an kullanılıyor"><span class="dot" aria-hidden="true"></span>{line}</span>{/each}
    <span class="spacer"></span>
    <ProfileSwitcher {app} />
    {#if canEdit}
      <button
        type="button"
        class="icon"
        class:on={editing}
        aria-label="Düzenle"
        aria-pressed={editing}
        title="Düzenle"
        onclick={() => (app.state.editing = !app.state.editing)}
      >
        <svg viewBox="0 0 16 16" aria-hidden="true"><path d="M3 11.5V13h1.5l7-7L10 4.5l-7 7zM11 3.5l1.5 1.5 1-1L12 2.5l-1 1z" /></svg>
      </button>
    {/if}
    <button type="button" class="icon" aria-label="Ayarlar" title="Ayarlar" onclick={() => (app.state.view = 'settings')}>
      <svg viewBox="0 0 16 16" aria-hidden="true"
        ><path
          d="M8 5.5a2.5 2.5 0 1 0 0 5 2.5 2.5 0 0 0 0-5zM6.9 1h2.2l.4 1.8 1.2.7 1.8-.6 1.1 1.9-1.4 1.2v1.4l1.4 1.2-1.1 1.9-1.8-.6-1.2.7-.4 1.8H6.9l-.4-1.8-1.2-.7-1.8.6-1.1-1.9 1.4-1.2V6.2L2.4 5l1.1-1.9 1.8.6 1.2-.7z"
        /></svg
      >
    </button>
  </header>

  <div class="modules" role="list">
    {#each modules as module, i (module.id)}
      {@const Module = MODULES[module.id]}
      <div
        class="slot"
        class:grow={module.id === 'notifications'}
        class:dragging={dragFrom === i}
        role="listitem"
        draggable={editing}
        ondragstart={(e) => {
          dragFrom = i
          e.dataTransfer?.setData('text/plain', module.id)
        }}
        ondragover={(e) => {
          if (editing) e.preventDefault()
        }}
        ondrop={(e) => {
          e.preventDefault()
          onDrop(i)
        }}
        ondragend={() => (dragFrom = null)}
        style:grid-column={profile.layout === 'full' ? `span ${SPAN[module.size]}` : undefined}
        style:grid-row={profile.layout === 'full' && module.size === 'l' ? 'span 2' : undefined}
      >
        {#if editing}
          <div class="edit-bar">
            <span class="grip" aria-hidden="true">⋮⋮</span>
            <span class="name">{MODULE_NAMES[module.id]}</span>
            <button
              type="button"
              class="size num"
              aria-label="{MODULE_NAMES[module.id]} boyutu"
              onclick={() => app.cycleModuleSize(module.id)}>{module.size.toUpperCase()}</button
            >
          </div>
        {/if}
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
  button {
    font: inherit;
    cursor: pointer;
  }
  .onair {
    display: inline-flex;
    align-items: center;
    gap: 5px;
    color: var(--text);
    font-size: 12px;
    white-space: nowrap;
    overflow: hidden;
    text-overflow: ellipsis;
    min-width: 0;
  }
  .onair .dot {
    width: 7px;
    height: 7px;
    border-radius: 50%;
    background: var(--warn);
    flex: none;
  }
  .icon {
    display: inline-flex;
    align-items: center;
    justify-content: center;
    width: 22px;
    height: 22px;
    padding: 0;
    border: 0;
    border-radius: 6px;
    background: transparent;
    color: var(--muted);
  }
  .icon svg {
    width: 14px;
    height: 14px;
    fill: currentColor;
  }
  .icon:hover,
  .icon.on {
    color: var(--accent);
  }
  .handle {
    padding: 2px 8px;
    border: 1px dashed color-mix(in srgb, var(--accent) 60%, transparent);
    border-radius: 6px;
    background: transparent;
    color: var(--accent);
    font-size: 11px;
    cursor: move;
    touch-action: none;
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
  .editing .slot {
    border-style: dashed;
    border-color: color-mix(in srgb, var(--accent) 45%, transparent);
    cursor: grab;
  }
  .slot.dragging {
    opacity: 0.5;
  }
  .edit-bar {
    display: flex;
    align-items: center;
    gap: 6px;
    padding: 4px 8px;
    border-bottom: 1px dashed color-mix(in srgb, var(--accent) 30%, transparent);
    color: var(--muted);
    font-size: 11px;
  }
  .edit-bar .name {
    flex: 1;
  }
  .size {
    min-width: 24px;
    padding: 1px 6px;
    border: 1px solid color-mix(in srgb, var(--accent) 60%, transparent);
    border-radius: 4px;
    background: transparent;
    color: var(--accent);
    font-size: 11px;
  }
</style>
