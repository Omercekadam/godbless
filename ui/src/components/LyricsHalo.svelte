<script lang="ts">
  import { untrack } from 'svelte'
  import { coverColors, type Rgb } from '../lib/media/colors'
  import { pickSession } from '../lib/media/lyrics'
  import type { AppState } from '../lib/state/app.svelte'

  // Soz kartinin cevresinde kapak renklerinde hale (A tasarimi): 2 px cerceve + bulanik parilti, ikisi de kartin
  // arkasinda (z-index -1: kart zemini ustte kalir, cerceve yalnizca kenarda gorunur). Parilti yalnizca vurusta
  // kisa bir atis yapar (element.animate); aralarda animasyon yok. Taban parlakligi sarkinin o anki genel
  // siddetini izler (sakin/nakarat). Dinleme yoksa sabit nefes.
  let { app, compact }: { app: AppState; compact: boolean } = $props()

  const FALLBACK: [Rgb, Rgb] = [
    [0, 0, 0],
    [0, 0, 0],
  ]
  const ACCENT_1 = 'var(--accent)'
  const ACCENT_2 = 'color-mix(in srgb, var(--accent) 55%, #ff3d7f)'

  const session = $derived(pickSession(Object.values(app.state.media)))
  const playing = $derived(session?.status === 'playing')
  const art = $derived(session ? app.state.arts[session.sessionId] : undefined)
  const beat = $derived(app.state.beat)
  const breathe = $derived(playing && beat.source === 'unavailable')
  const base = $derived(playing ? (breathe ? 0.3 : 0.25 + 0.35 * beat.level) : 0.18)

  let colors = $state<[string, string]>([ACCENT_1, ACCENT_2])
  let glow = $state<HTMLElement | null>(null)

  $effect(() => {
    const url = art
    let live = true
    void coverColors(url, FALLBACK).then(([a, b]) => {
      if (!live) return
      const css = (c: Rgb, fallback: string) => (c === FALLBACK[0] || c === FALLBACK[1] ? fallback : `rgb(${c[0]} ${c[1]} ${c[2]})`)
      colors = [css(a, ACCENT_1), css(b, ACCENT_2)]
    })
    return () => (live = false)
  })

  const reduced = typeof matchMedia === 'function' && matchMedia('(prefers-reduced-motion: reduce)').matches
  // Acilista bekleyen eski vurus atilmaz: yalnizca bundan sonraki vuruslar atar.
  let lastSeq = untrack(() => app.state.beat.seq)
  $effect(() => {
    const seq = beat.seq
    if (seq === lastSeq) return
    lastSeq = seq
    if (!glow || reduced || !playing) return
    const peak = Math.min(1, base + 0.4 * beat.strength)
    const at = (k: number) => base + (peak - base) * k
    // 5 adimli sonme (yumusak cikis egrisine yakin): 60 kare/sn ara cizim yerine yalnizca 5 cizim. Surekli
    // ara cizimde ekran karti sureci + arayuz ~%2,6 CPU ekliyordu (olcum 2026-12-06), adimli hali olcum gurultusu icinde.
    glow.animate(
      [
        { opacity: peak, transform: 'scale(1.03)', offset: 0 },
        { opacity: at(0.45), transform: 'scale(1.013)', offset: 0.25 },
        { opacity: at(0.15), transform: 'scale(1.004)', offset: 0.55 },
        { opacity: base, transform: 'scale(1)', offset: 1 },
      ],
      { duration: 400, easing: 'steps(5, end)' },
    )
  })
</script>

{#if app.state.settings.lyricsGlow}
  <div class="halo" class:compact style:--c1={colors[0]} style:--c2={colors[1]} aria-hidden="true">
    <div class="ring" style:opacity={playing ? 0.75 : 0.4}></div>
    <div class="glow" class:breathe bind:this={glow} style:opacity={base}></div>
  </div>
{/if}

<style>
  .halo {
    position: absolute;
    inset: 0;
    z-index: -1;
    pointer-events: none;
    border-radius: inherit;
    --spread: 16px;
  }
  .halo.compact {
    --spread: 10px;
  }
  .ring {
    position: absolute;
    inset: -2px;
    border-radius: inherit;
    background: linear-gradient(120deg, var(--c1), var(--c2));
    transition: opacity 0.5s ease;
  }
  /* Parilti: filtre yerine golge (bir kez cizilir; filter: blur her karede yeniden bulaniklasiyordu, olcum
     2026-12-06). Taban parlakligi gecissiz degisir: seviye adimlari kucuk, surekli animasyon olmasin. */
  .glow {
    position: absolute;
    inset: 0;
    border-radius: inherit;
    box-shadow:
      calc(var(--spread) * -0.3) calc(var(--spread) * -0.2) var(--spread) calc(var(--spread) * 0.25) var(--c1),
      calc(var(--spread) * 0.3) calc(var(--spread) * 0.2) var(--spread) calc(var(--spread) * 0.25) var(--c2);
    will-change: transform, opacity;
  }
  .breathe {
    animation: breathe 2.5s ease-in-out infinite;
  }
  @keyframes breathe {
    50% {
      opacity: 0.12;
    }
  }
  @media (prefers-reduced-motion: reduce) {
    .breathe {
      animation: none;
    }
  }
</style>
