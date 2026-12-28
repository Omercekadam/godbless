<script lang="ts">
  import type { Component } from 'svelte'
  import { activeProfile, columnCount, columnOf, GROWS, MODULE_NAMES, type ModuleId, type ModuleSize } from '../lib/profiles/profiles'
  import type { AppState } from '../lib/state/app.svelte'
  import AudioModule from './AudioModule.svelte'
  import CalendarModule from './CalendarModule.svelte'
  import CardsModule from './CardsModule.svelte'
  import ClockModule from './ClockModule.svelte'
  import HabitsModule from './HabitsModule.svelte'
  import LyricsHalo from './LyricsHalo.svelte'
  import LyricsModule from './LyricsModule.svelte'
  import MediaModule from './MediaModule.svelte'
  import NetworkModule from './NetworkModule.svelte'
  import NoteEditor from './NoteEditor.svelte'
  import NotesModule from './NotesModule.svelte'
  import NotificationsModule from './NotificationsModule.svelte'
  import PhotoModule from './PhotoModule.svelte'
  import ProfileSwitcher from './ProfileSwitcher.svelte'
  import ShortcutsModule from './ShortcutsModule.svelte'
  import SpectrumModule from './SpectrumModule.svelte'
  import SystemModule from './SystemModule.svelte'
  import TimerModule from './TimerModule.svelte'
  import UsageModule from './UsageModule.svelte'

  // Panel (spec 5.1, 5.4): seritte moduller alt alta. Tamda sutunlar (genislige gore 1-3): her sutun ekrani yukaridan
  // asagi doldurur, buyuyen moduller (bildirimler, notlar, gorevler, ses, kisayollar) kalan yeri S/M/L oraninda
  // paylasir, digerleri icerigi kadar yer kaplar; bosluk kalmaz (Faz 4).
  // Duzenleme modu (spec 5.5) yalnizca normal modda: surukle-birak sira ve sutun, S/M/L, paneli tasima tutamagi.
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
    notes: NotesModule,
    claude: UsageModule,
    lyrics: LyricsModule,
    habits: HabitsModule,
    calendar: CalendarModule,
    spectrum: SpectrumModule,
    photo: PhotoModule,
  }
  // Kucuk ses karti yalnizca iki satirdir; bos yer kaplamasin.
  const grows = (m: { id: ModuleId; size: ModuleSize }) => GROWS.includes(m.id) && !(m.id === 'audio' && m.size === 's')
  const WEIGHT: Record<ModuleSize, number> = { s: 1, m: 2, l: 3 }
  const STRIP_HIDDEN: ModuleId[] = ['cards', 'shortcuts', 'notes', 'calendar']

  const profile = $derived(activeProfile(app.state.profiles!))
  const canEdit = $derived(app.state.perfMode === 'normal')
  const gameOn = $derived(app.state.profiles!.activeId === app.state.profiles!.gameProfileId)
  const editing = $derived(canEdit && app.state.editing)
  // Gorevler, notlar ve kisayollar seritte gorunmez (spec 7).
  const modules = $derived(profile.modules.filter((m) => !(STRIP_HIDDEN.includes(m.id) && profile.layout === 'strip')))
  let width = $state(1600)
  const count = $derived(columnCount(width))
  const columns = $derived(
    Array.from({ length: count }, (_, c) => modules.filter((m) => columnOf(m, count) === c)),
  )
  // Yayinda gostergesi (spec 2, 7.1): mikrofonu / kamerayi su an kullanan uygulamalar.
  const onAir = $derived(
    [
      app.state.privacy.microphone.length ? `Mikrofon · ${app.state.privacy.microphone.join(', ')}` : '',
      app.state.privacy.webcam.length ? `Kamera · ${app.state.privacy.webcam.join(', ')}` : '',
    ].filter(Boolean),
  )

  let dragId = $state<ModuleId | null>(null)

  // Bir modulun ustune birakinca onun onune ve sutununa; sutunun bos kismina birakinca sutunun sonuna.
  function dropOn(col: number, beforeId: ModuleId | null) {
    if (dragId !== null) app.placeModule(dragId, col, beforeId)
    dragId = null
  }
</script>

<div class="panel" class:strip={profile.layout === 'strip'} class:full={profile.layout === 'full'} class:editing>
  <div class="backdrop" aria-hidden="true"></div>
  <header class="bar">
    {#if editing}
      <button type="button" class="handle" aria-label="Paneli taşı" onpointerdown={app.startDrag}>Paneli taşı</button>
    {/if}
    {#if app.state.hidden}<span class="badge">Gizli mod</span>{/if}
    {#if app.state.restoredFromBackup}<span class="notice">Ayarlar yedekten geri yüklendi</span>{/if}
    {#each onAir as line (line)}<span class="onair" title="Şu an kullanılıyor"><span class="dot" aria-hidden="true"></span>{line}</span>{/each}
    <span class="spacer"></span>
    {#if app.state.update.status === 'ready' && app.state.perfMode === 'normal'}
      <button type="button" class="update" title="{app.state.update.next} kurulacak, panel birkaç saniye kapanır" onclick={app.applyUpdate}>Güncelleme hazır</button>
      {#if app.state.update.notes}<button type="button" class="coming" onclick={app.news.next}>Neler geliyor?</button>{/if}
    {/if}
    <ProfileSwitcher {app} />
    <!-- Oyun modu elle (otomatik algilama yok): oyun profiline gecer, tekrar basinca geri doner. -->
    <button
      type="button"
      class="icon"
      class:on={gameOn}
      aria-pressed={gameOn}
      aria-label="Oyun modu"
      title={gameOn ? 'Oyun modunu kapat' : 'Oyun modunu aç'}
      onclick={app.toggleGameMode}
    >
      <svg viewBox="0 0 16 16" aria-hidden="true"
        ><path
          d="M4.5 4h7a3.5 3.5 0 0 1 3.4 4.3l-.6 2.6a1.9 1.9 0 0 1-3.3.8L9.8 10H6.2l-1.2 1.7a1.9 1.9 0 0 1-3.3-.8l-.6-2.6A3.5 3.5 0 0 1 4.5 4zM4.25 5.75v1h-1v1.5h1v1h1.5v-1h1v-1.5h-1v-1zM10.5 6.4a.85.85 0 1 0 0 1.7.85.85 0 0 0 0-1.7zm1.6 1.6a.85.85 0 1 0 0 1.7.85.85 0 0 0 0-1.7z"
        /></svg
      >
    </button>
    {#if canEdit}
      <button
        type="button"
        class="icon"
        aria-label={profile.layout === 'strip' ? 'Tam ekrana geç' : 'Şeride geç'}
        title={profile.layout === 'strip' ? 'Tam ekrana geç' : 'Şeride geç'}
        onclick={app.toggleLayout}
      >
        {#if profile.layout === 'strip'}
          <svg viewBox="0 0 16 16" aria-hidden="true"><path d="M2 2h5v1.5H4.6l3 3-1.1 1.1-3-3V7H2zM14 14H9v-1.5h2.4l-3-3 1.1-1.1 3 3V9H14z" /></svg>
        {:else}
          <svg viewBox="0 0 16 16" aria-hidden="true"><path d="M6.5 2H8v6H2V6.5h3.4L1.5 2.6 2.6 1.5l3.9 3.9zM9.5 14H8V8h6v1.5h-3.4l3.9 3.9-1.1 1.1-3.9-3.9z" /></svg>
        {/if}
      </button>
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

  {#snippet slot(module: (typeof modules)[number], col: number)}
    {@const Module = MODULES[module.id]}
    <div
      class="slot"
      data-module={module.id}
      class:grow={grows(module)}
      class:dragging={dragId === module.id}
      class:halo-host={module.id === 'lyrics' && app.state.settings.lyricsGlow}
      role="listitem"
      draggable={editing}
      ondragstart={(e) => {
        if (!editing) return // gorev karti surukleniyor, modul degil
        dragId = module.id
        e.dataTransfer?.setData('text/plain', module.id)
      }}
      ondragover={(e) => {
        if (editing) e.preventDefault()
      }}
      ondrop={(e) => {
        e.preventDefault()
        e.stopPropagation()
        dropOn(col, module.id)
      }}
      ondragend={() => (dragId = null)}
      style:flex-grow={profile.layout === 'full' && grows(module) ? WEIGHT[module.size] : undefined}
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
      {#if module.id === 'lyrics'}<LyricsHalo {app} compact={profile.layout === 'strip'} />{/if}
      <Module {app} size={module.size} layout={profile.layout} />
    </div>
  {/snippet}

  {#if profile.layout === 'full'}
    <div class="modules columns" bind:clientWidth={width} style:grid-template-columns="repeat({count}, minmax(0, 1fr))">
      {#each columns as list, col (col)}
        <div
          class="column"
          role="list"
          ondragover={(e) => {
            if (editing) e.preventDefault()
          }}
          ondrop={(e) => {
            e.preventDefault()
            dropOn(col, null)
          }}
        >
          {#each list as module (module.id)}
            {@render slot(module, col)}
          {/each}
          {#if editing}<div class="drop-tail" aria-hidden="true">Buraya bırak</div>{/if}
        </div>
      {/each}
    </div>
  {:else}
    <div class="modules" role="list">
      {#each modules as module (module.id)}
        {@render slot(module, -1)}
      {/each}
    </div>
  {/if}
  {#if app.state.openNote}
    <NoteEditor {app} />
  {/if}
  {#if app.state.removed}
    {@const gone = app.state.removed}
    <div class="removed" role="status">
      <span class="what">{gone.label}</span>
      <span>çöp kutusunda</span>
      <button type="button" onclick={() => app.trash.restore(gone.id)}>Geri al</button>
    </div>
  {/if}
</div>

<style>
  /* Ozel arka plan (CarPlay/Cam temalari): sabit katman, ustunde karartma. Degisken yoksa hicbir sey cizilmez. */
  .backdrop {
    position: fixed;
    inset: 0;
    z-index: -1;
    background: var(--bg-image, none) center / cover no-repeat;
    pointer-events: none;
  }
  .backdrop::after {
    content: '';
    position: absolute;
    inset: 0;
    background: rgb(0 0 0 / var(--bg-dim, 0));
  }
  /* Cam: kart zemini arka planin onceden bulaniklastirilmis kopyasi (sabit konum: kartin arkasina denk gelen parca)
     + %10 beyaz. backdrop-filter kullanilmaz: GPU kapaliyken her cizimde islemcide yeniden bulaniklastirirdi. */
  :global([data-skeleton='cam']) .slot {
    background:
      linear-gradient(rgb(255 255 255 / var(--glass-film, 0.1)), rgb(255 255 255 / var(--glass-film, 0.1))),
      linear-gradient(rgb(0 0 0 / var(--glass-shade, 0)), rgb(0 0 0 / var(--glass-shade, 0))),
      linear-gradient(rgb(0 0 0 / var(--bg-dim, 0)), rgb(0 0 0 / var(--bg-dim, 0))),
      var(--bg-blur, linear-gradient(var(--card), var(--card))) center / cover fixed;
    box-shadow: inset 0 1px 0 rgb(255 255 255 / 0.14);
    text-shadow: var(--glass-shadow, 0 1px 2px rgb(0 0 0 / 0.4));
  }
  :global(.glass-clear[data-skeleton='cam']) .slot {
    --muted: rgb(255 255 255 / 0.86);
  }
  :global(.bg-bright[data-skeleton='cam']) .slot {
    text-shadow: var(--glass-shadow, 0 1px 3px rgb(0 0 0 / 0.65));
  }
  :global([data-skeleton='carplay']) .panel,
  :global([data-skeleton='cam']) .panel {
    gap: 10px;
  }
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
  .removed {
    position: fixed;
    z-index: 15;
    bottom: 18px;
    left: 50%;
    transform: translateX(-50%);
    display: flex;
    align-items: baseline;
    gap: 6px;
    max-width: min(480px, calc(100% - 24px));
    box-sizing: border-box;
    padding: 9px 14px;
    border-radius: var(--radius);
    background: var(--text);
    color: var(--bg);
    font-size: 14px;
  }
  .removed .what {
    min-width: 0;
    overflow: hidden;
    text-overflow: ellipsis;
    white-space: nowrap;
    font-weight: 600;
  }
  .removed span {
    white-space: nowrap;
  }
  .removed button {
    margin-left: 10px;
    padding: 0;
    border: 0;
    background: none;
    color: inherit;
    font: inherit;
    font-weight: 600;
    text-decoration: underline;
    cursor: pointer;
  }
  .coming {
    padding: 0;
    border: 0;
    background: none;
    color: var(--text);
    font: inherit;
    text-decoration: underline;
    cursor: pointer;
  }
  .notice {
    color: var(--muted);
    font-size: 11px;
    letter-spacing: var(--label-spacing);
  }
  button {
    font: inherit;
    cursor: pointer;
  }
  .update {
    padding: 2px 10px;
    border: 1px solid var(--accent);
    border-radius: 999px;
    background: color-mix(in srgb, var(--accent) 18%, transparent);
    color: var(--text);
    font-size: 12px;
    white-space: nowrap;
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
  /* Sigmayan kartlar kaydirilir. Eksi kenar boslugu: soz kartinin halesi kaydirma kutusunda degil, pencere kenarinda kesilir. */
  .modules {
    flex: 1;
    min-height: 0;
    margin: -8px;
    padding: 8px;
    overflow: hidden auto;
  }
  .strip .modules > .slot {
    flex-shrink: 0;
  }
  .strip .modules {
    display: flex;
    flex-direction: column;
    gap: 8px;
  }
  .columns {
    display: grid;
    gap: 8px;
  }
  .column {
    display: flex;
    flex-direction: column;
    gap: 8px;
  }
  .column > .slot {
    flex: 0 0 auto;
  }
  .column > .slot.grow {
    flex-basis: 0;
    min-height: 120px;
  }
  .drop-tail {
    flex: 1;
    min-height: 40px;
    border: 1px dashed color-mix(in srgb, var(--accent) 35%, transparent);
    border-radius: var(--radius);
    color: var(--muted);
    font-size: 11px;
    display: flex;
    align-items: center;
    justify-content: center;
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
  /* Soz karti isigi: hale yuvanin disina tasar ve butun kartlarin arkasinda kalir (LyricsHalo, z-index -1). */
  .slot.halo-host {
    position: relative;
    overflow: visible;
  }
  .strip .modules > .slot.grow {
    flex: 1 0 0;
    min-height: 120px;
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
