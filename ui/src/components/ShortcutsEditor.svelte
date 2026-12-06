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

  // Baslat menusu: liste cekirdekten istenir, ad ile suzulur; secilen belirtec gonderilir.
  let pickingApp = $state(false)
  let appFilter = $state('')
  const startApps = $derived(
    (app.state.startApps ?? []).filter((a) => a.name.toLocaleLowerCase('tr').includes(appFilter.trim().toLocaleLowerCase('tr'))).slice(0, 50),
  )
  function openAppPicker() {
    pickingApp = true
    appFilter = ''
    app.shortcuts.loadStartApps()
  }

  // Grup: var olan kisayollardan en fazla 8 tanesi secilir; grup acilinca hepsi sirayla acilir.
  const MAX_GROUP = 8
  let grouping = $state(false)
  let groupName = $state('')
  let groupIds = $state<string[]>([])
  const groupable = $derived(items.filter((s) => s.kind !== 'group'))
  function toggleMember(id: string) {
    groupIds = groupIds.includes(id) ? groupIds.filter((x) => x !== id) : groupIds.length < MAX_GROUP ? [...groupIds, id] : groupIds
  }
  function addGroup() {
    const name = groupName.trim().slice(0, 40)
    if (!name || groupIds.length === 0) return
    app.shortcuts.addGroup(name, groupIds)
    grouping = false
    groupName = ''
    groupIds = []
  }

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
          {#if s.icon}<img class="mini" src={s.icon} alt="" />{/if}
          <span class="muted detail">{s.detail}</span>
          <button type="button" class="link" onclick={() => app.shortcuts.pickIcon(s.id)}>Simge…</button>
          {#if s.icon}<button type="button" class="link danger" onclick={() => app.shortcuts.clearIcon(s.id)}>Simgeyi kaldır</button>{/if}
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
      <button type="button" class="link" onclick={openAppPicker}>Başlat menüsünden ekle…</button>
      <button type="button" class="link" onclick={() => app.shortcuts.pick('app')}>Uygulama dosyası ekle…</button>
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
    {#if pickingApp}
      <div class="picker">
        <div class="row">
          <input type="text" placeholder="Uygulama ara" aria-label="Uygulama ara" bind:value={appFilter} use:keyboardFocus={app.keyboard} />
          <button type="button" class="link" onclick={() => (pickingApp = false)}>Kapat</button>
        </div>
        {#if app.state.startApps === null}
          <p class="muted">Başlat menüsü okunuyor…</p>
        {:else}
          <ul class="apps">
            {#each startApps as a (a.token)}
              <li>
                <button
                  type="button"
                  class="link"
                  onclick={() => {
                    app.shortcuts.addStartApp(a.token)
                    pickingApp = false
                  }}>{a.name}</button
                >
              </li>
            {:else}
              <li class="muted">Eşleşen uygulama yok</li>
            {/each}
          </ul>
        {/if}
      </div>
    {/if}
    {#if groupable.length > 0}
      {#if grouping}
        <div class="picker">
          <div class="row">
            <input type="text" maxlength="40" placeholder="Grup adı (ör. Beach Game)" aria-label="Grup adı" bind:value={groupName} use:keyboardFocus={app.keyboard} />
            <button type="button" class="link" disabled={!groupName.trim() || groupIds.length === 0} onclick={addGroup}>Grubu kaydet</button>
            <button type="button" class="link" onclick={() => (grouping = false)}>Vazgeç</button>
          </div>
          <ul class="apps">
            {#each groupable as g (g.id)}
              <li>
                <label><input type="checkbox" checked={groupIds.includes(g.id)} onchange={() => toggleMember(g.id)} /> {g.name}</label>
              </li>
            {/each}
          </ul>
          <p class="muted">Seçilenler sırayla açılır; en fazla {MAX_GROUP}. Açık olan uygulama yeniden açılmaz, öne gelir.</p>
        </div>
      {:else}
        <div class="row"><button type="button" class="link" onclick={() => (grouping = true)}>Grup oluştur…</button></div>
      {/if}
    {/if}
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
  <p class="muted">Uygulama zaten açıksa penceresi öne getirilir. Betikler argümansız çalışır; .ps1 dosyaları Windows'un betik çalıştırma ilkesine uyar.</p>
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
  .mini {
    width: 20px;
    height: 20px;
    border-radius: 5px;
    object-fit: cover;
  }
  .picker {
    display: flex;
    flex-direction: column;
    gap: 6px;
    padding: 8px;
    border: 1px solid color-mix(in srgb, var(--text) 14%, transparent);
    border-radius: 6px;
  }
  .apps {
    display: flex;
    flex-direction: column;
    gap: 4px;
    max-height: 220px;
    margin: 0;
    padding: 0;
    overflow-y: auto;
    list-style: none;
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
