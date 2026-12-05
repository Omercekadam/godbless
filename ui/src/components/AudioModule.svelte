<script lang="ts">
  import type { AudioTarget } from '../lib/bridge/types'
  import type { ModuleSize } from '../lib/profiles/profiles'
  import type { AppState } from '../lib/state/app.svelte'

  // Ses (spec 7, Faz 3): seritte cikis cihazi + mikrofon durumu; tamda cihaz degistirme, cikis ve mikrofon sesi,
  // uygulama bazinda ses. Mikrofon kapaliyken yazi + kenar cizgisiyle belirtilir (yalniz renk degil).
  let { app, layout }: { app: AppState; size: ModuleSize; layout: 'strip' | 'full' } = $props()

  const a = $derived(app.state.audio)
  const pct = (v: number) => `${Math.round(v * 100)}`

  // Kaydirici surukleme sirasinda en fazla ~12 komut/sn; birakinca son deger kesin gider.
  let lastSent = 0
  function slide(target: AudioTarget, value: number, appId: string | null, final: boolean) {
    const now = performance.now()
    if (!final && now - lastSent < 80) return
    lastSent = now
    app.audio.setVolume(target, value / 100, appId)
  }
</script>

<section class="module" class:strip={layout === 'strip'}>
  {#if !a}
    <p class="muted">Ses bilgisi bekleniyor</p>
  {:else if layout === 'strip'}
    <div class="row">
      <span class="device" title={a.output?.name ?? ''}>{a.output?.name ?? 'Çıkış yok'}</span>
      {#if a.output}
        <button type="button" class="chip" aria-pressed={a.output.muted} onclick={() => app.audio.setMute('output', !a.output!.muted)}>
          {a.output.muted ? 'Ses kapalı' : `Ses %${pct(a.output.volume)}`}
        </button>
      {/if}
      {#if a.input}
        <button type="button" class="chip" class:off={a.input.muted} aria-pressed={a.input.muted} onclick={() => app.audio.setMute('input', !a.input!.muted)}>
          {a.input.muted ? 'Mikrofon kapalı' : 'Mikrofon açık'}
        </button>
      {/if}
    </div>
  {:else}
    {#if a.outputs.length > 0}
      <select aria-label="Çıkış cihazı" value={a.outputs.find((o) => o.isDefault)?.id ?? ''} onchange={(e) => app.audio.setDefault(e.currentTarget.value)}>
        {#each a.outputs as o (o.id)}<option value={o.id}>{o.name}</option>{/each}
      </select>
    {/if}

    {#each [{ target: 'output' as const, label: 'Çıkış', ep: a.output }, { target: 'input' as const, label: 'Mikrofon', ep: a.input }] as line (line.target)}
      {#if line.ep}
        <div class="line" class:off={line.ep.muted}>
          <button
            type="button"
            class="mute"
            aria-pressed={line.ep.muted}
            aria-label="{line.label} {line.ep.muted ? 'aç' : 'kapat'}"
            onclick={() => app.audio.setMute(line.target, !line.ep!.muted)}>{line.ep.muted ? `${line.label} kapalı` : line.label}</button
          >
          <input
            type="range"
            min="0"
            max="100"
            aria-label="{line.label} sesi"
            value={pct(line.ep.volume)}
            oninput={(e) => slide(line.target, Number(e.currentTarget.value), null, false)}
            onchange={(e) => slide(line.target, Number(e.currentTarget.value), null, true)}
          />
          <span class="num muted">{pct(line.ep.volume)}</span>
        </div>
      {/if}
    {/each}

    {#if a.apps.length > 0}
      <h3 class="section">Uygulamalar</h3>
      {#each a.apps as ap (ap.id)}
        <div class="line" class:off={ap.muted}>
          <button
            type="button"
            class="mute"
            aria-pressed={ap.muted}
            aria-label="{ap.name} {ap.muted ? 'aç' : 'kapat'}"
            onclick={() => app.audio.setMute('app', !ap.muted, ap.id)}>{ap.muted ? `${ap.name} kapalı` : ap.name}</button
          >
          <input
            type="range"
            min="0"
            max="100"
            aria-label="{ap.name} sesi"
            value={pct(ap.volume)}
            oninput={(e) => slide('app', Number(e.currentTarget.value), ap.id, false)}
            onchange={(e) => slide('app', Number(e.currentTarget.value), ap.id, true)}
          />
          <span class="num muted">{pct(ap.volume)}</span>
        </div>
      {/each}
    {/if}
  {/if}
</section>

<style>
  .module {
    display: flex;
    flex-direction: column;
    gap: 6px;
    padding: 8px 10px;
    min-height: 0;
    overflow-y: auto;
  }
  .row {
    display: flex;
    align-items: center;
    gap: 6px;
    min-width: 0;
  }
  .device {
    flex: 1;
    min-width: 0;
    overflow: hidden;
    text-overflow: ellipsis;
    white-space: nowrap;
    font-size: 13px;
  }
  .chip,
  .mute {
    padding: 2px 8px;
    border: 1px solid color-mix(in srgb, var(--text) 20%, transparent);
    border-radius: 999px;
    background: transparent;
    color: var(--text);
    font: inherit;
    font-size: 12px;
    white-space: nowrap;
    cursor: pointer;
  }
  .chip.off,
  .off .mute {
    border-color: var(--warn);
    color: var(--warn);
  }
  .line {
    display: grid;
    grid-template-columns: minmax(90px, 40%) 1fr 30px;
    align-items: center;
    gap: 8px;
  }
  .mute {
    overflow: hidden;
    text-overflow: ellipsis;
    text-align: left;
    border-radius: 6px;
  }
  input[type='range'] {
    width: 100%;
    accent-color: var(--accent);
  }
  select {
    padding: 4px 6px;
    border: 1px solid color-mix(in srgb, var(--text) 20%, transparent);
    border-radius: 4px;
    background: var(--bg);
    color: var(--text);
    font: inherit;
    font-size: 13px;
  }
  .section {
    margin: 6px 0 0;
    color: var(--muted);
    font-size: 11px;
    font-weight: 500;
    letter-spacing: var(--label-spacing);
  }
  .muted {
    margin: 0;
    color: var(--muted);
    font-size: 12px;
    text-align: right;
  }
  p.muted {
    text-align: left;
  }
</style>
