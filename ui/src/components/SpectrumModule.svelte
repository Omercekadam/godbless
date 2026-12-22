<script lang="ts">
  import { coverColors, type Rgb } from '../lib/media/colors'
  import { pickSession } from '../lib/media/lyrics'
  import { BARS, ease, smooth } from '../lib/media/spectrum'
  import type { ModuleSize } from '../lib/profiles/profiles'
  import type { AppState } from '../lib/state/app.svelte'

  // Ses spektrumu: calan muzigin 40 ince cubugu, kapak renklerinde; taban duz, one cikan tonlar yumusak tepe olur.
  // Cekirdek yalnizca muzik uygulamasinin sesini isler. Ses yokken cizim durur; oyun modunda hic istenmez.
  // Cizim hizi veriyle ayni (30/sn), ekranin degil: requestAnimationFrame ana ekranin hizinda (180 Hz) calisiyor ve
  // tek basina ~%3,5 CPU ekliyordu (olcum 2026-12-22; 60/sn ile ~%1,4, 30/sn ile ~%0,7).
  let { app, size, layout }: { app: AppState; size: ModuleSize; layout: 'strip' | 'full' } = $props()

  const HEIGHT = { full: { s: 48, m: 96, l: 170 }, strip: { s: 28, m: 48, l: 90 } }
  const height = $derived(HEIGHT[layout][size])
  const FRAME_MS = 1000 / 30
  const FALLBACK: [Rgb, Rgb] = [
    [100, 210, 255],
    [255, 100, 170],
  ]

  const session = $derived(pickSession(Object.values(app.state.media)))
  const art = $derived(session ? app.state.arts[session.sessionId] : undefined)
  const note = $derived(
    app.state.perfMode === 'game' ? 'Oyun modunda kapalı' : session?.status === 'playing' && app.state.beat.source === 'unavailable' ? 'Bu uygulamanın sesi alınamıyor' : '',
  )

  let canvas = $state<HTMLCanvasElement | null>(null)
  let width = $state(0)
  let colors = $state<[Rgb, Rgb]>(FALLBACK)

  $effect(() => {
    const url = art
    let live = true
    void coverColors(url, FALLBACK).then((c) => live && (colors = c))
    return () => (live = false)
  })

  $effect(() => {
    const ctx = canvas?.getContext('2d')
    if (!canvas || !ctx || width === 0) return
    const ratio = window.devicePixelRatio || 1
    const w = width
    const h = height
    canvas.width = Math.round(w * ratio)
    canvas.height = Math.round(h * ratio)
    ctx.scale(ratio, ratio)
    const gradient = ctx.createLinearGradient(0, 0, w, 0)
    gradient.addColorStop(0, `rgb(${colors[0].join(' ')})`)
    gradient.addColorStop(1, `rgb(${colors[1].join(' ')})`)

    const pitch = w / BARS
    const bar = Math.max(2, Math.min(7, pitch * 0.42))
    const draw = () => {
      ctx.clearRect(0, 0, w, h)
      ctx.fillStyle = gradient
      ctx.beginPath()
      for (let i = 0; i < BARS; i++) {
        const tall = Math.max(bar, (current[i] / 100) * h)
        ctx.roundRect(i * pitch + (pitch - bar) / 2, h - tall, bar, tall, bar / 2)
      }
      ctx.fill()
    }

    let last = performance.now()
    const step = () => {
      const now = performance.now()
      const moving = ease(current, target, Math.min(100, now - last))
      last = now
      draw()
      return moving
    }

    // Kare gelmez olursa (durdurma, kaynak kesilmesi) cubuklar kendi hizinda tabana iner.
    let idle: ReturnType<typeof setTimeout> | undefined
    const settle = () => {
      target = []
      if (step()) idle = setTimeout(settle, FRAME_MS)
    }
    const off = app.bridge.on('media.spectrum', ({ bars }) => {
      target = smooth(bars)
      step()
      clearTimeout(idle)
      idle = setTimeout(settle, 300)
    })
    draw()
    idle = setTimeout(settle, 300)
    return () => {
      off()
      clearTimeout(idle)
    }
  })

  // Boyut ya da renk degisince cizim kaldigi yerden surer.
  const current: number[] = new Array<number>(BARS).fill(0)
  let target: number[] = []
</script>

<section class="module" aria-label="Ses spektrumu">
  <div class="stage" bind:clientWidth={width} style:height="{height}px">
    <canvas bind:this={canvas} aria-hidden="true"></canvas>
    {#if note}<span class="note">{note}</span>{/if}
  </div>
</section>

<style>
  .module {
    padding: 10px 12px;
  }
  .stage {
    position: relative;
  }
  canvas {
    position: absolute;
    inset: 0;
    width: 100%;
    height: 100%;
  }
  .note {
    position: absolute;
    top: 0;
    left: 0;
    color: var(--muted);
    font-size: 12px;
  }
</style>
