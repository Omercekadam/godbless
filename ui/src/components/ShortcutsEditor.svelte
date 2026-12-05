<script lang="ts">
  import { keyboardFocus } from '../lib/actions/keyboard'
  import type { ShortcutAction } from '../lib/bridge/types'
  import type { AppState } from '../lib/state/app.svelte'

  // Kisayol yonetimi (Ayarlar). Uygulama/klasor/betik Windows dosya seciciyle eklenir (cekirdek acar); site yalnizca
  // http/https. Kayitlar cekirdekte durur, burada yalnizca ad/sira/silme degisir.
  let { app }: { app: AppState } = $props()

  const ACTIONS: { id: ShortcutAction; name: string }[] = [
    { id: 'lock', name: 'Kilitle' },
    { id: 'screenOff', name: 'Ekranı kapat' },
    { id: 'muteMic', name: 'Mikrofonu kapat/aç' },
    { id: 'muteOutput', name: 'Sesi kapat/aç' },
  ]
  const MAX = 48

  let siteName = $state('')
  let siteUrl = $state('')
  let siteError = $state('')

  const items = $derived(app.state.shortcuts)

  function addSite() {
    let url = siteUrl.trim()
    if (url && !/^[a-z]+:/i.test(url)) url = `https://${url}`
    if (!/^https?:\/\/[^\s/@]+\.[^\s@]+/i.test(url) || url.length > 2048) {
      siteError = 'Geçerli bir web adresi yazın (http/https)'
      return
    }
    siteError = ''
    app.shortcuts.addSite(siteName.trim().slice(0, 40), url)
    siteName = ''
    siteUrl = ''
  }
</script>

<div class="editor">
  {#if items.length > 0}
    <ol class="list">
      {#each items as s, i (s.id)}
        <li>
          <input
            type="text"
            maxlength="40"
            aria-label="Kısayol adı"
            value={s.name}
            use:keyboardFocus={app.keyboard}
            onchange={(e) => {
              const name = e.currentTarget.value.trim()
              if (name) app.shortcuts.rename(s.id, name)
            }}
          />
          <span class="muted detail">{s.detail}</span>
          <button type="button" class="link" aria-label="Yukarı" disabled={i === 0} onclick={() => app.shortcuts.move(s.id, i - 1)}>↑</button>
          <button type="button" class="link" aria-label="Aşağı" disabled={i === items.length - 1} onclick={() => app.shortcuts.move(s.id, i + 1)}>↓</button>
          <button type="button" class="link danger" onclick={() => app.shortcuts.remove(s.id)}>Sil</button>
        </li>
      {/each}
    </ol>
  {:else}
    <p class="muted">Henüz kısayol yok.</p>
  {/if}

  {#if items.length < MAX}
    <div class="row">
      <button type="button" class="link" onclick={() => app.shortcuts.pick('app')}>Uygulama ekle…</button>
      <button type="button" class="link" onclick={() => app.shortcuts.pick('folder')}>Klasör ekle…</button>
      <button type="button" class="link" onclick={() => app.shortcuts.pick('script')}>Betik ekle…</button>
      <select
        aria-label="Eylem ekle"
        value=""
        onchange={(e) => {
          const v = e.currentTarget.value as ShortcutAction
          if (v) app.shortcuts.addAction(v)
          e.currentTarget.value = ''
        }}
      >
        <option value="">Eylem ekle…</option>
        {#each ACTIONS as a (a.id)}<option value={a.id}>{a.name}</option>{/each}
      </select>
    </div>
    <form
      class="row"
      onsubmit={(e) => {
        e.preventDefault()
        addSite()
      }}
    >
      <input type="text" maxlength="40" placeholder="Ad (isteğe bağlı)" aria-label="Site adı" bind:value={siteName} use:keyboardFocus={app.keyboard} />
      <input type="text" placeholder="github.com" aria-label="Site adresi" bind:value={siteUrl} use:keyboardFocus={app.keyboard} />
      <button type="submit" class="link">Site ekle</button>
    </form>
    {#if siteError}<p class="warn">{siteError}</p>{/if}
  {:else}
    <p class="muted">En fazla {MAX} kısayol</p>
  {/if}
  <p class="muted">Betikler argümansız çalışır; .ps1 dosyaları Windows'un betik çalıştırma ilkesine uyar.</p>
</div>

<style>
  .editor {
    display: flex;
    flex-direction: column;
    gap: 8px;
  }
  .list {
    display: flex;
    flex-direction: column;
    gap: 4px;
    margin: 0;
    padding: 0;
    list-style: none;
  }
  li,
  .row {
    display: flex;
    align-items: center;
    flex-wrap: wrap;
    gap: 8px;
  }
  input,
  select {
    padding: 4px 6px;
    border: 1px solid color-mix(in srgb, var(--text) 20%, transparent);
    border-radius: 4px;
    background: var(--bg);
    color: var(--text);
    font: inherit;
  }
  .detail {
    flex: 1;
    min-width: 0;
    overflow: hidden;
    text-overflow: ellipsis;
    white-space: nowrap;
  }
  .muted {
    margin: 0;
    color: var(--muted);
    font-size: 12px;
  }
  .warn {
    margin: 0;
    color: var(--warn);
    font-size: 13px;
  }
  .link {
    padding: 0;
    border: 0;
    background: none;
    color: var(--accent);
    font: inherit;
    cursor: pointer;
  }
  .link:disabled {
    color: var(--muted);
    cursor: default;
  }
  .danger {
    color: var(--muted);
  }
</style>
