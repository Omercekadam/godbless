<script lang="ts">
  import { cubicOut } from 'svelte/easing'
  import { fly } from 'svelte/transition'
  import { lineAt, lyricsKey, pickSession, untilNext } from '../lib/media/lyrics'
  import type { ModuleSize } from '../lib/profiles/profiles'
  import type { AppState } from '../lib/state/app.svelte'

  // Sarki sozleri: calan parcanin LRCLIB'deki senkron sozleri, su anki satir vurgulu.
  // Konum medya durumundan gelir ve yerel olarak ilerletilir; zamanlayici yalnizca bir sonraki satirin
  // basladigi ana kurulur (surekli yenileme yok), bu yuzden oyun modunda da calisir.
  // Animasyon: tek satirda eski satir yukari suzulup kaybolur, yenisi asagidan gelir. Cok satirda tum liste
  // yumusakca kayar ve o anki satir ortada buyur; yalnizca transform/opacity (GPU kapali, surekli animasyon yok).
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
    const now = Date.now() // receivedAt geri okunmaz: efekt kendini tetiklerdi
    receivedAt = now
    tickNow = now
  })

  const position = $derived(
    session?.positionMs == null ? null : session.positionMs + (playing ? Math.max(0, tickNow - receivedAt) : 0),
  )
  const index = $derived(position === null ? -1 : lineAt(lines, position))

  // Cok satirli gorunum: su anki satirin ortasi pencerenin ortasina gelecek kadar kaydirma.
  let viewportH = $state(0)
  let items = $state<HTMLElement[]>([])
  let offset = $state(0)
  $effect(() => {
    const el = items[Math.max(0, index)]
    void lines
    offset = el ? viewportH / 2 - (el.offsetTop + el.offsetHeight / 2) : 0
  })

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
    <div class="one-box">
      {#key index}
        <p
          class="one"
          class:wait={index < 0}
          in:fly={{ y: 14, duration: 450, easing: cubicOut }}
          out:fly={{ y: -14, duration: 300, easing: cubicOut }}
        >
          {index < 0 ? '♪' : text(lines[index].text)}
        </p>
      {/key}
    </div>
  {:else}
    <div class="viewport" style:--lines={count} bind:clientHeight={viewportH}>
      <ol class="lines" style:transform="translateY({offset}px)">
        {#each lines as line, i (i)}
          <li bind:this={items[i]} class:now={i === index} class:past={i < index} class:gap={!line.text.trim()}>
            {text(line.text)}
          </li>
        {/each}
      </ol>
    </div>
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
  /* Tek satir: eski ve yeni satir ayni hucrede ust uste gecer. */
  .one-box {
    display: grid;
    min-height: 2.6em;
    align-items: center;
    overflow: hidden;
  }
  .one {
    grid-area: 1 / 1;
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
  /* Cok satir: liste pencerede kayar, ust ve alt kenar yumusakca solar. */
  .viewport {
    position: relative;
    height: calc(var(--lines) * 1.75em + 0.5em);
    overflow: hidden;
    -webkit-mask-image: linear-gradient(transparent, #000 22%, #000 78%, transparent);
    mask-image: linear-gradient(transparent, #000 22%, #000 78%, transparent);
  }
  .lines {
    display: flex;
    flex-direction: column;
    gap: 0.45em;
    margin: 0;
    padding: 0;
    list-style: none;
    transition: transform 0.65s cubic-bezier(0.22, 1, 0.36, 1);
    will-change: transform;
  }
  /* Hepsi ayni kalinlikta: vurgu yalnizca opaklik ve olcekle, boylece satirlar yeniden kirilip ziplamaz. */
  .lines li {
    color: var(--text);
    font-weight: 600;
    opacity: 0.42;
    overflow-wrap: anywhere;
    transform: scale(0.94);
    transform-origin: left center;
    transition:
      opacity 0.5s ease,
      transform 0.65s cubic-bezier(0.22, 1, 0.36, 1);
  }
  .lines li.past {
    opacity: 0.22;
  }
  .lines li.now {
    opacity: 1;
    transform: scale(1);
  }
  .lines li.gap {
    letter-spacing: 0.3em;
  }
  /* Pencere yuksekligi em ile; yazi boyu pencerede verilir ki satir sayisi tutsun. */
  .full .viewport {
    font-size: 16px;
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
  @media (prefers-reduced-motion: reduce) {
    .lines,
    .lines li {
      transition: none;
    }
  }
</style>
