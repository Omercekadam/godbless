<script lang="ts">
  import { keyboardFocus } from '../lib/actions/keyboard'
  import type { AppState } from '../lib/state/app.svelte'
  import {
    colorsOf,
    contrastWarnings,
    exportTheme,
    importTheme,
    MAX_THEMES,
    ROLE_NAMES,
    ROLES,
    uniqueId,
    type Colors,
    type CustomTheme,
    type Role,
  } from '../lib/theme/custom'

  // Tema editoru (spec 8.4): 8 renk rolu, canli kontrast kontrolu (uyarir, engellemez), kayitli temalar,
  // dosyayla disa/ice aktarma. Yalnizca normal modda acilir. Degisiklik aninda uygulanir.
  let { app }: { app: AppState } = $props()

  const themes = $derived(app.state.themes.items)
  const selectedId = $derived(app.state.settings.themeId)
  const selected = $derived(themes.find((t) => t.id === selectedId) ?? null)
  const warnings = $derived(selected ? contrastWarnings(selected.colors) : null)
  let importError = $state('')
  let fileInput = $state<HTMLInputElement>()

  function save(items: CustomTheme[]) {
    app.setThemes({ version: 1, items })
  }

  function create() {
    if (themes.length >= MAX_THEMES) return
    const base = selected?.colors ?? colorsOf(app.state.settings.skeleton)
    const theme: CustomTheme = { id: uniqueId(themes), name: `Tema ${themes.length + 1}`, skeleton: app.state.settings.skeleton, colors: { ...base } }
    save([...themes, theme])
    app.setTheme(theme.id)
  }

  function setColor(role: Role, value: string) {
    if (!selected) return
    const colors: Colors = { ...selected.colors, [role]: value.toUpperCase() }
    save(themes.map((t) => (t.id === selected.id ? { ...t, colors } : t)))
  }

  function rename(name: string) {
    if (!selected || !name.trim()) return
    save(themes.map((t) => (t.id === selected.id ? { ...t, name: name.trim().slice(0, 40) } : t)))
  }

  function remove() {
    if (!selected) return
    app.setTheme(null)
    save(themes.filter((t) => t.id !== selected.id))
  }

  function download() {
    if (!selected) return
    const url = URL.createObjectURL(new Blob([exportTheme(selected)], { type: 'application/json' }))
    const a = document.createElement('a')
    a.href = url
    a.download = `${selected.name.replace(/[^\p{L}\p{N} _-]/gu, '').trim() || 'tema'}.godbless-tema.json`
    a.click()
    setTimeout(() => URL.revokeObjectURL(url), 1000)
  }

  async function upload(file: File | undefined) {
    importError = ''
    if (!file) return
    const theme = file.size <= 10_000 ? importTheme(await file.text(), themes) : null
    if (!theme || themes.length >= MAX_THEMES) {
      importError = 'Dosya bir godbless teması değil'
      return
    }
    save([...themes, theme])
    app.setTheme(theme.id)
  }
</script>

<div class="editor">
  <div class="row">
    <select
      aria-label="Renk teması"
      value={selectedId ?? ''}
      onchange={(e) => app.setTheme(e.currentTarget.value || null)}
    >
      <option value="">İskeletin renkleri</option>
      {#each themes as t (t.id)}<option value={t.id}>{t.name}</option>{/each}
    </select>
    <button type="button" class="link" onclick={create}>Yeni tema</button>
    <button type="button" class="link" onclick={() => fileInput?.click()}>İçe aktar</button>
    <input bind:this={fileInput} type="file" accept=".json,application/json" hidden onchange={(e) => upload(e.currentTarget.files?.[0])} />
  </div>
  {#if importError}<p class="warn">{importError}</p>{/if}

  {#if selected}
    <label class="field">
      <span>Ad</span>
      <input type="text" maxlength="40" aria-label="Tema adı" value={selected.name} use:keyboardFocus={app.keyboard} onchange={(e) => rename(e.currentTarget.value)} />
    </label>
    <div class="roles">
      {#each ROLES as role (role)}
        <label class="role">
          <input type="color" aria-label={ROLE_NAMES[role]} value={selected.colors[role]} oninput={(e) => setColor(role, e.currentTarget.value)} />
          <span>{ROLE_NAMES[role]}</span>
          <span class="num muted">{selected.colors[role]}</span>
        </label>
      {/each}
    </div>
    {#if warnings && (warnings.low.length > 0 || warnings.similar)}
      <ul class="warnings">
        {#each warnings.low as w (w.role)}
          <li>{ROLE_NAMES[w.role]} karta göre okunaksız: {w.ratio}:1 (en az {w.min}:1)</li>
        {/each}
        {#if warnings.similar}<li>Önemli ve uyarı renkleri birbirine çok yakın</li>{/if}
      </ul>
    {:else}
      <p class="muted">Kontrast yeterli</p>
    {/if}
    <div class="row">
      <button type="button" class="link" onclick={download}>Dışa aktar</button>
      <button type="button" class="link danger" onclick={remove}>Sil</button>
    </div>
  {/if}
</div>

<style>
  .editor {
    display: flex;
    flex-direction: column;
    gap: 8px;
  }
  .row {
    display: flex;
    flex-wrap: wrap;
    align-items: center;
    gap: 10px;
  }
  .roles {
    display: grid;
    grid-template-columns: repeat(auto-fill, minmax(150px, 1fr));
    gap: 6px 12px;
  }
  .role {
    display: flex;
    align-items: center;
    gap: 6px;
    font-size: 13px;
  }
  .role input {
    width: 28px;
    height: 22px;
    padding: 0;
    border: 1px solid color-mix(in srgb, var(--text) 25%, transparent);
    border-radius: 4px;
    background: none;
  }
  .field {
    display: flex;
    flex-direction: column;
    gap: 4px;
  }
  .field input,
  select {
    padding: 4px 6px;
    border: 1px solid color-mix(in srgb, var(--text) 20%, transparent);
    border-radius: 4px;
    background: var(--bg);
    color: var(--text);
    font: inherit;
  }
  .muted {
    margin: 0;
    color: var(--muted);
    font-size: 12px;
  }
  .warn,
  .warnings {
    margin: 0;
    color: var(--warn);
    font-size: 13px;
  }
  .warnings {
    padding-left: 18px;
  }
  .link {
    padding: 0;
    border: 0;
    background: none;
    color: var(--accent);
    font: inherit;
    cursor: pointer;
  }
  .danger {
    color: var(--muted);
  }
</style>
