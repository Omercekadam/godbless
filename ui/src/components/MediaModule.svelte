<script lang="ts">
  import type { MediaState } from '../lib/bridge/types'
  import { isCompact, type ModuleSize } from '../lib/profiles/profiles'
  import type { AppState } from '../lib/state/app.svelte'

  // Medya (spec 7): seritte "Parca · Sanatci" + oynat/duraklat; tamda kapak, ilerleme, onceki/sonraki, oturum secici.
  // Ilerleme cubugu yalnizca normal modda saniyede bir yerel olarak ilerletilir; oyun modunda durur.
  let { app, size, layout }: { app: AppState; size: ModuleSize; layout: 'strip' | 'full' } = $props()

  let selected = $state<string | null>(null)
  let tickNow = $state(Date.now())
  let receivedAt = $state(Date.now())

  const sessions = $derived(Object.values(app.state.media))
  const current = $derived<MediaState | undefined>(
    sessions.find((s) => s.sessionId === selected) ?? sessions.find((s) => s.isCurrent) ?? sessions[0],
  )
  const art = $derived(current ? app.state.arts[current.sessionId] : undefined)
  const animate = $derived(app.state.perfMode === 'normal' && current?.status === 'playing')
  const position = $derived(
    current?.positionMs == null
      ? null
      : Math.min(current.durationMs ?? Infinity, current.positionMs + (animate ? Math.max(0, tickNow - receivedAt) : 0)),
  )
  const progress = $derived(position !== null && current?.durationMs ? (position / current.durationMs) * 100 : 0)

  $effect(() => {
    // Yeni durum geldi: yerel ilerletme o andan baslar.
    void current?.positionMs
    void current?.status
    const now = Date.now() // receivedAt geri okunmaz: efekt kendini tetiklerdi
    receivedAt = now
    tickNow = now
  })

  $effect(() => {
    if (!animate) return
    const timer = setInterval(() => (tickNow = Date.now()), 1000)
    return () => clearInterval(timer)
  })

  const label = $derived(current ? [current.title, current.artist].filter(Boolean).join(' · ') : '')
  const toggle = () => current && app.mediaCommand('playPause', current.sessionId)
</script>

<section class="module" class:large={size === 'l' && layout === 'full'}>
  {#if !current}
    <p class="empty">Çalan bir şey yok</p>
  {:else if isCompact(layout, size)}
    <div class="strip">
      {#if art}<img class="thumb" src={art} alt="" />{/if}
      <button type="button" class="title" onclick={() => app.focusApp(current.sessionId)}>{label}</button>
      {#if layout === 'full'}<button type="button" class="control" aria-label="Önceki" onclick={() => app.mediaCommand('previous', current.sessionId)}>⏮</button>{/if}
      <button type="button" class="control" aria-label="Oynat/duraklat" onclick={toggle}>
        {current.status === 'playing' ? '❚❚' : '▶'}
      </button>
      {#if layout === 'full'}<button type="button" class="control" aria-label="Sonraki" onclick={() => app.mediaCommand('next', current.sessionId)}>⏭</button>{/if}
    </div>
  {:else}
    <div class="full-body">
      {#if art}<img class="art" src={art} alt="" />{:else}<div class="art placeholder"></div>{/if}
      <div class="info">
        <button type="button" class="title big" onclick={() => app.focusApp(current.sessionId)}>{current.title}</button>
        <span class="artist">{current.artist}</span>
        <span class="source">{current.app}</span>
        {#if position !== null}
          <div class="bar"><div class="fill" style:width="{progress}%"></div></div>
        {/if}
        <div class="controls">
          <button type="button" aria-label="Önceki" onclick={() => app.mediaCommand('previous', current.sessionId)}>⏮</button>
          <button type="button" aria-label="Oynat/duraklat" onclick={toggle}>{current.status === 'playing' ? '❚❚' : '▶'}</button>
          <button type="button" aria-label="Sonraki" onclick={() => app.mediaCommand('next', current.sessionId)}>⏭</button>
        </div>
      </div>
    </div>
    {#if sessions.length > 1}
      <div class="sessions">
        {#each sessions as s (s.sessionId)}
          <button type="button" class:active={s.sessionId === current.sessionId} onclick={() => (selected = s.sessionId)}>
            {s.app}
          </button>
        {/each}
      </div>
    {/if}
  {/if}
</section>

<style>
  .module {
    padding: 8px 10px;
  }
  .empty {
    margin: 0;
    color: var(--muted);
  }
  button {
    border: 0;
    background: transparent;
    color: var(--text);
    font: inherit;
    cursor: pointer;
  }
  .strip {
    display: flex;
    align-items: center;
    gap: 8px;
  }
  .thumb {
    flex: none;
    width: 28px;
    height: 28px;
    border-radius: 6px;
    object-fit: cover;
  }
  .title {
    min-width: 0;
    overflow: hidden;
    text-overflow: ellipsis;
    white-space: nowrap;
    padding: 0;
    text-align: left;
  }
  .strip .title {
    flex: 1;
  }
  .title.big {
    font-size: 15px;
    font-weight: 600;
  }
  .control,
  .controls button {
    flex: none;
    width: 28px;
    height: 28px;
    border-radius: 999px;
    color: var(--text);
  }
  .control:hover,
  .controls button:hover {
    background: color-mix(in srgb, var(--text) 10%, transparent);
  }
  .full-body {
    display: flex;
    gap: 12px;
  }
  .art {
    flex: none;
    width: 96px;
    height: 96px;
    border-radius: calc(var(--radius) - 2px);
    object-fit: cover;
  }
  .large .art {
    width: 168px;
    height: 168px;
  }
  .large .title.big {
    font-size: 22px;
  }
  .large .artist {
    font-size: 16px;
  }
  .large .info {
    justify-content: center;
    gap: 6px;
  }
  .placeholder {
    background: color-mix(in srgb, var(--text) 8%, transparent);
  }
  .info {
    display: flex;
    flex-direction: column;
    gap: 2px;
    min-width: 0;
    flex: 1;
  }
  .artist,
  .source {
    color: var(--muted);
    overflow: hidden;
    text-overflow: ellipsis;
    white-space: nowrap;
  }
  .source {
    font-size: 11px;
  }
  .bar {
    height: 3px;
    margin: 6px 0 2px;
    border-radius: 2px;
    background: color-mix(in srgb, var(--text) 12%, transparent);
  }
  .fill {
    height: 3px;
    border-radius: 2px;
    background: var(--muted);
  }
  .controls {
    display: flex;
    gap: 4px;
  }
  .sessions {
    display: flex;
    gap: 6px;
    margin-top: 8px;
  }
  .sessions button {
    padding: 2px 8px;
    border-radius: 6px;
    color: var(--muted);
    font-size: 11px;
  }
  .sessions button.active {
    color: var(--text);
    background: color-mix(in srgb, var(--text) 10%, transparent);
  }
</style>
