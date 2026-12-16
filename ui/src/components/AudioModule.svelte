<script lang="ts">
  import type { AudioTarget } from '../lib/bridge/types'
  import { isCompact, type ModuleSize } from '../lib/profiles/profiles'
  import type { AppState } from '../lib/state/app.svelte'

  // Ses (spec 7, Faz 3): seritte cikis cihazi + mikrofon durumu ve altinda kaydiricilar (kullanici istegi);
  // tamda cihaz degistirme, cikis ve mikrofon sesi, uygulama bazinda ses. Mikrofon kapaliyken yazi + kenar cizgisiyle belirtilir (yalniz renk degil).
  let { app, size, layout }: { app: AppState; size: ModuleSize; layout: 'strip' | 'full' } = $props()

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

{#snippet slider(label: string, target: AudioTarget, volume: number, appId: string | null)}
  <input
    type="range"
    min="0"
    max="100"
    aria-label="{label} sesi"
    value={pct(volume)}
    oninput={(e) => slide(target, Number(e.currentTarget.value), appId, false)}
    onchange={(e) => slide(target, Number(e.currentTarget.value), appId, true)}
  />
  <span class="num muted">{pct(volume)}</span>
{/snippet}

<section class="module" class:large={size === 'l' && layout === 'full'}>
  {#if !a}
    <p class="muted">Ses bilgisi bekleniyor</p>
  {:else if isCompact(layout, size)}
    <!-- Seritte cihaz adi + sessiz dugmeleri, altinda kaydiricilar (sessize alma ust satirdaki dugmelerle). -->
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
    {#if a.output}
      <div class="line compact" class:off={a.output.muted}>
        <span class="label">Çıkış</span>
        {@render slider('Çıkış', 'output', a.output.volume, null)}
      </div>
    {/if}
    {#if a.input}
      <div class="line compact" class:off={a.input.muted}>
        <span class="label">Mikrofon</span>
        {@render slider('Mikrofon', 'input', a.input.volume, null)}
      </div>
    {/if}
    {#each size === 's' ? [] : a.apps as ap (ap.id)}
      <div class="line compact" class:off={ap.muted}>
        <button
          type="button"
          class="label link"
          aria-pressed={ap.muted}
          aria-label="{ap.name} {ap.muted ? 'aç' : 'kapat'}"
          title={ap.muted ? `${ap.name} kapalı` : ap.name}
          onclick={() => app.audio.setMute('app', !ap.muted, ap.id)}>{ap.name}</button
        >
        {@render slider(ap.name, 'app', ap.volume, ap.id)}
      </div>
    {/each}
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
          {@render slider(line.label, line.target, line.ep.volume, null)}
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
          {@render slider(ap.name, 'app', ap.volume, ap.id)}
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
  .large {
    gap: 12px;
  }
  .large .line {
    min-height: 32px;
  }
  .line.compact {
    grid-template-columns: minmax(56px, 30%) 1fr 28px;
    gap: 6px;
  }
  .label {
    min-width: 0;
    overflow: hidden;
    text-overflow: ellipsis;
    white-space: nowrap;
    color: var(--muted);
    font-size: 12px;
  }
  .label.link {
    padding: 0;
    border: 0;
    background: none;
    font: inherit;
    font-size: 12px;
    text-align: left;
    cursor: pointer;
  }
  .off .label {
    color: var(--warn);
    text-decoration: line-through;
  }
  .mute {
    overflow: hidden;
    text-overflow: ellipsis;
    text-align: left;
    border-radius: 6px;
  }
  .large .mute {
    padding: 6px 10px;
    font-size: 14px;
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
