<script lang="ts">
  import { onMount, untrack } from 'svelte'
  import { keyboardFocus } from '../lib/actions/keyboard'
  import { addErrorText, FEED_COLORS, type CalendarFeed } from '../lib/calendar/events'
  import type { AppState } from '../lib/state/app.svelte'

  // Ayarlar'daki Takvim bolumu: bagli takvimler ve Google / Apple icin adim adim baglama.
  let { app }: { app: AppState } = $props()

  const feeds = $derived(app.state.calendar.feeds)
  let guide = $state<'google' | 'apple' | null>(null)
  let url = $state('')
  let tried = $state('')
  let dropping = $state<string | null>(null)
  let root: HTMLElement

  // Takvim kartindaki "Bagla"dan gelindiyse bu bolum acik gelir.
  onMount(() => {
    if (!app.state.settingsCalendars) return
    app.state.settingsCalendars = false
    if (feeds.length === 0) guide = 'google'
    root.scrollIntoView?.({ block: 'center' })
  })

  const clock = new Intl.DateTimeFormat('tr-TR', { hour: '2-digit', minute: '2-digit' })
  const statusText = (f: CalendarFeed) =>
    ({
      ok: f.updatedAt ? `Son yenileme ${clock.format(f.updatedAt)}` : '',
      loading: 'Okunuyor…',
      gone: 'Adres artık çalışmıyor; silip yeniden bağla',
      network: 'Ulaşılamadı, yeniden denenecek',
    })[f.status]

  function open(which: 'google' | 'apple') {
    guide = guide === which ? null : which
    url = tried = ''
  }
  function add() {
    tried = url.trim()
    if (tried && !app.state.calendar.adding) app.calendar.add(tried)
  }
  // Takvim eklenince kutu bosalir, rehber kapanir.
  let count = untrack(() => app.state.calendar.feeds.length)
  $effect(() => {
    if (feeds.length > count) {
      url = ''
      guide = null
    }
    count = feeds.length
  })
  function remove(id: string) {
    if (dropping === id) {
      app.calendar.remove(id)
      dropping = null
    } else dropping = id
  }
</script>

<div class="feeds" bind:this={root}>
  {#each feeds as f (f.id)}
    <div class="feed">
      <button type="button" class="color" style:background={FEED_COLORS[f.color]} title="Rengi değiştir" aria-label="{f.name}: rengi değiştir" onclick={() => app.calendar.color(f.id)}></button>
      <span class="name">{f.name}</span>
      <span class="status" class:bad={f.status === 'gone' || f.status === 'network'}>{statusText(f)}</span>
      <button type="button" class="link" onclick={() => remove(f.id)}>{dropping === f.id ? 'Silinsin mi?' : 'Sil'}</button>
    </div>
  {:else}
    <p class="muted">Google ya da Apple takvimini bağla; derslerin ve etkinliklerin takvim kartında görünsün.</p>
  {/each}

  <div class="row">
    <button type="button" class="pill" class:on={guide === 'google'} aria-expanded={guide === 'google'} onclick={() => open('google')}>+ Google Takvim</button>
    <button type="button" class="pill" class:on={guide === 'apple'} aria-expanded={guide === 'apple'} onclick={() => open('apple')}>+ Apple Takvim</button>
    {#if feeds.length > 0}<button type="button" class="link" onclick={app.calendar.refresh}>Şimdi yenile</button>{/if}
  </div>

  {#if guide}
    <div class="guide">
      {#if guide === 'google'}
        <ol>
          <li><button type="button" class="link" onclick={() => app.calendar.openSite('google')}>Google Takvim ayarlarını aç</button> (bilgisayarda; telefondaki uygulamada bu ayar yok).</li>
          <li>Solda <b>Takvimlerimin ayarları</b> altında takvimine, sonra <b>Takvimi entegre et</b>’e tıkla.</li>
          <li>En alttaki <b>iCal biçimindeki gizli adres</b>i kopyala ve buraya yapıştır. Üstündeki “herkese açık adres” başlıkları vermez.</li>
        </ol>
        <p class="muted">Takvimin gizli kalır. Adres şifre gibidir, kimseyle paylaşma. Okul ya da iş hesabında bu kutu yoksa yönetici kapatmış olabilir.</p>
      {:else}
        <ul>
          <li><b>Bilgisayardan:</b> <button type="button" class="link" onclick={() => app.calendar.openSite('apple')}>iCloud Takvim’i aç</button>, soldaki listede takviminin yanındaki <b>Takvim Bilgileri</b> düğmesine tıkla, <b>Genel Takvim</b>’i açıp <b>Kopyala</b>’ya bas.</li>
          <li><b>iPhone’dan:</b> Takvim uygulamasında <b>Takvimler</b>’e, takviminin yanındaki <b>ⓘ</b>’ye dokun, <b>Herkese Açık Takvim</b>’i aç, <b>Bağlantıyı Paylaş</b> ile kendine gönder.</li>
          <li>Bağlantıyı buraya yapıştır (<code>webcal://</code> ile başlar).</li>
        </ul>
        <p class="muted">Apple gizli adres vermiyor: bağlantıyı bilen herkes bu takvimi görebilir. Özel şeylerin varsa panel için ayrı bir takvim aç.</p>
      {/if}
      <div class="row">
        <input
          type="text"
          maxlength="2048"
          autocomplete="off"
          spellcheck="false"
          placeholder={guide === 'google' ? 'https://calendar.google.com/calendar/ical/…/basic.ics' : 'webcal://p00-caldav.icloud.com/published/2/…'}
          aria-label="Takvim adresi"
          use:keyboardFocus={app.keyboard}
          bind:value={url}
          onkeydown={(e) => e.key === 'Enter' && add()}
        />
        <button type="button" class="pill" disabled={app.state.calendar.adding || !url.trim()} onclick={add}>{app.state.calendar.adding ? 'Okunuyor…' : 'Bağla'}</button>
      </div>
      {#if app.state.calendar.error && url.trim() === tried}<p class="bad" role="alert">{addErrorText(app.state.calendar.error, tried)}</p>{/if}
      <p class="muted">Yalnızca okunur: panelden eklediğin görev takvimine yazılmaz. Panel 15 dakikada bir bakar; yeni etkinlik, {guide === 'google' ? 'Google' : 'Apple'} bağlantıyı güncelleyince görünür.</p>
    </div>
  {/if}
</div>

<style>
  .feeds,
  .guide {
    display: flex;
    flex-direction: column;
    gap: 8px;
  }
  .guide {
    padding: 10px 12px;
    border: 1px solid color-mix(in srgb, var(--text) 15%, transparent);
    border-radius: 8px;
  }
  .feed,
  .row {
    display: flex;
    flex-wrap: wrap;
    align-items: center;
    gap: 8px;
  }
  button {
    border: 0;
    background: transparent;
    color: inherit;
    font: inherit;
    cursor: pointer;
  }
  .color {
    flex: none;
    width: 16px;
    height: 16px;
    padding: 0;
    border-radius: 50%;
  }
  .name {
    flex: 1;
    min-width: 0;
    overflow-wrap: anywhere;
  }
  .status,
  .muted {
    margin: 0;
    color: var(--muted);
    font-size: 12px;
  }
  .bad {
    margin: 0;
    color: var(--warn);
    font-size: 13px;
  }
  .link {
    padding: 0;
    color: var(--accent);
  }
  .pill {
    padding: 4px 12px;
    border: 1px solid color-mix(in srgb, var(--text) 25%, transparent);
    border-radius: 999px;
  }
  .pill:hover:not(:disabled),
  .pill.on {
    border-color: var(--accent);
    color: var(--accent);
  }
  .pill:disabled {
    opacity: 0.5;
    cursor: default;
  }
  ol,
  ul {
    display: flex;
    flex-direction: column;
    gap: 6px;
    margin: 0;
    padding-left: 20px;
    list-style: disc;
  }
  ol {
    list-style: decimal;
  }
  input {
    flex: 1;
    min-width: 160px;
    padding: 6px 8px;
    border: 1px solid color-mix(in srgb, var(--text) 20%, transparent);
    border-radius: 6px;
    background: var(--bg);
    color: var(--text);
    font: inherit;
  }
</style>
