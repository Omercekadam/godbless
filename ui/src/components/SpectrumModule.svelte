<script lang="ts">
  import { coverColors, type Rgb } from '../lib/media/colors'
  import { pickSession } from '../lib/media/lyrics'
  import { BARS, ease, smooth } from '../lib/media/spectrum'
  import type { ModuleSize } from '../lib/profiles/profiles'
  import type { AppState } from '../lib/state/app.svelte'

  // Ses spektrumu: calan muzigin 40 ince cubugu, kapak renklerinde; taban duz, one cikan tonlar yumusak tepe olur.
  // Cekirdek yalnizca muzik uygulamasinin sesini isler. Ses yokken cizim dongusu durur; oyun modunda hic istenmez.
  let { app, size, layout }: { app: AppState; size: ModuleSize; layout: 'strip' | 'full' } = $props()

  const HEIGHT: Record<ModuleSize, number> = { s: 56, m: 96, l: 150 }
  const height = $derived(layout === 'strip' ? 48 : HEIGHT[size])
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

    const step = w / BARS
    const bar = Math.max(2, Math.min(7, step * 0.42))
    const draw = () => {
      ctx.clearRect(0, 0, w, h)
      ctx.fillStyle = gradient
      ctx.beginPath()
      for (let i = 0; i < BARS; i++) {
        const tall = Math.max(bar, (current[i] / 100) * h)
        ctx.roundRect(i * step + (step - bar) / 2, h - tall, bar, tall, bar / 2)
      }
      ctx.fill()
    }

    let frame = 0
    let last = 0
    const tick = (now: number) => {
      const moving = ease(current, target, Math.min(100, now - last))
      last = now
      draw()
      frame = moving ? requestAnimationFrame(tick) : 0
    }
    const wake = () => {
      if (frame) return
      last = performance.now()
      frame = requestAnimationFrame(tick)
    }

    // Kare gelmez olursa (durdurma, kaynak kesilmesi) cubuklar tabana iner.
    let idle: ReturnType<typeof setTimeout> | undefined
    const off = app.bridge.on('media.spectrum', ({ bars }) => {
      target = smooth(bars)
      wake()
      clearTimeout(idle)
      idle = setTimeout(() => {
        target = []
        wake()
      }, 300)
    })
    draw()
    wake()
    return () => {
      off()
      clearTimeout(idle)
      cancelAnimationFrame(frame)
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
