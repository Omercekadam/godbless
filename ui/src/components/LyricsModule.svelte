<script lang="ts">
  import { lineAt, lyricsKey, pickSession, untilNext, windowAround } from '../lib/media/lyrics'
  import type { ModuleSize } from '../lib/profiles/profiles'
  import type { AppState } from '../lib/state/app.svelte'

  // Sarki sozleri: calan parcanin LRCLIB'deki senkron sozleri, su anki satir vurgulu.
  // Konum medya durumundan gelir ve yerel olarak ilerletilir; zamanlayici yalnizca bir sonraki satirin
  // basladigi ana kurulur (surekli yenileme yok), bu yuzden oyun modunda da calisir.
  let { app, size, layout }: { app: AppState; size: ModuleSize; layout: 'strip' | 'full' } = $props()

  const COUNT: Record<'strip' | 'full', Record<ModuleSize, number>> = {
    strip: { s: 1, m: 3, l: 5 },
    full: { s: 3, m: 7, l: 11 },
  }

  const session = $derived(pickSession(Object.values(app.state.media)))
  const data = $derived(session ? app.state.lyrics[lyricsKey(session.title, session.artist)] : undefined)
  const lines = $derived(data?.status === 'ok' ? (data.lines ?? []) : [])
  const playing = $derived(session?.status === 'playing')
  const count = $derived(COUNT[layout][size])

  let receivedAt = $state(Date.now())
  let tickNow = $state(Date.now())

  $effect(() => {
    // Yeni durum ya da parca: yerel ilerletme o andan baslar.
    void session?.positionMs
    void session?.status
    void session?.title
    receivedAt = Date.now()
    tickNow = receivedAt
  })

  const position = $derived(
    session?.positionMs == null ? null : session.positionMs + (playing ? Math.max(0, tickNow - receivedAt) : 0),
  )
  const index = $derived(position === null ? -1 : lineAt(lines, position))
  const range = $derived(windowAround(lines.length, index, count))
  const shown = $derived(lines.slice(range[0], range[1]))

  $effect(() => {
    if (!playing || position === null || lines.length === 0) return
    const wait = untilNext(lines, position)
    if (wait === null) return
    const timer = setTimeout(() => (tickNow = Date.now()), wait + 30)
    return () => clearTimeout(timer)
  })

  const message = $derived(
    !session
      ? 'Çalan bir şey yok'
      : !data || data.status === 'loading'
        ? 'Sözler aranıyor…'
        : data.status === 'instrumental'
          ? 'Enstrümantal'
          : data.status === 'none'
            ? 'Bu şarkının senkron sözü bulunamadı'
            : data.status === 'error'
              ? 'Sözler şu an alınamıyor'
              : data.status === 'plain' && layout === 'strip'
                ? 'Bu şarkıda yalnızca senkronsuz söz var'
                : '',
  )
  const text = (s: string) => (s.trim() ? s : '♪')
</script>

<section class="module" class:full={layout === 'full'} data-size={size}>
  {#if message}
    <p class="empty">{message}</p>
  {:else if data?.status === 'plain'}
    <p class="hint">Bu şarkıda yalnızca senkronsuz söz var</p>
    <div class="plain">{data.plain}</div>
  {:else if count === 1}
    <p class="one" class:wait={index < 0}>{index < 0 ? '♪' : text(lines[index].text)}</p>
  {:else}
    <ol class="lines">
      {#each shown as line, i (range[0] + i)}
        <li class:now={range[0] + i === index} class:past={range[0] + i < index}>{text(line.text)}</li>
      {/each}
    </ol>
  {/if}
  {#if layout === 'full' && session && data && data.status !== 'loading'}
    <span class="source">Sözler: LRCLIB</span>
  {/if}
</section>

<style>
  .module {
    padding: 8px 10px;
  }
  .empty,
  .hint {
    margin: 0;
    color: var(--muted);
  }
  .hint {
    font-size: 11px;
    margin-bottom: 4px;
  }
  .one {
    display: -webkit-box;
    -webkit-line-clamp: 2;
    line-clamp: 2;
    -webkit-box-orient: vertical;
    overflow: hidden;
    margin: 0;
    font-size: 15px;
    font-weight: 600;
    overflow-wrap: anywhere;
  }
  .one.wait {
    color: var(--muted);
  }
  .lines {
    display: flex;
    flex-direction: column;
    gap: 4px;
    margin: 0;
    padding: 0;
    list-style: none;
  }
  .lines li {
    color: var(--muted);
    overflow-wrap: anywhere;
    transition: color 0.2s;
  }
  .lines li.past {
    opacity: 0.55;
  }
  .lines li.now {
    color: var(--text);
    font-size: 15px;
    font-weight: 600;
  }
  .full .lines li.now {
    font-size: 18px;
  }
  .plain {
    max-height: 260px;
    overflow-y: auto;
    white-space: pre-wrap;
    color: var(--text);
    overflow-wrap: anywhere;
  }
  .module[data-size='s'] .plain {
    max-height: 120px;
  }
  .module[data-size='l'] .plain {
    max-height: 420px;
  }
  .source {
    display: block;
    margin-top: 6px;
    color: var(--muted);
    font-size: 10px;
    letter-spacing: var(--label-spacing);
  }
</style>
