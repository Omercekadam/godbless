<script lang="ts">
  import { untrack } from 'svelte'
  import { keyboardFocus } from '../lib/actions/keyboard'
  import { isValidHotkey } from '../lib/settings/hotkey'
  import type { AiStatus, UpdateState } from '../lib/bridge/types'
  import type { Settings } from '../lib/settings/settings'
  import type { AppState } from '../lib/state/app.svelte'
  import { SKELETONS } from '../lib/theme/skeletons'
  import BackgroundEditor from './BackgroundEditor.svelte'
  import CalendarFeeds from './CalendarFeeds.svelte'
  import type { SkeletonId } from '../lib/theme/types'
  import ProfileEditor from './ProfileEditor.svelte'
  import ShortcutsEditor from './ShortcutsEditor.svelte'
  import ThemeEditor from './ThemeEditor.svelte'
  import TrashList from './TrashList.svelte'

  // Ayarlar (spec 5–8): profiller, tema, bildirimler, oyun istisnalari, kisayollar, Windows ile baslama, kurulum.
  let { app }: { app: AppState } = $props()

  const MIN = 60_000
  const HOUR = 3_600_000
  const THEMES: { id: SkeletonId; name: string }[] = [
    { id: 'sakin', name: 'Sakin' },
    { id: 'kokpit', name: 'Kokpit' },
    { id: 'sicak', name: 'Sıcak' },
    { id: 'carplay', name: 'CarPlay' },
    { id: 'cam', name: 'Cam' },
  ]
  const HOTKEYS: { key: keyof Settings['hotkeys']; label: string }[] = [
    { key: 'hidden', label: 'Gizli mod kısayolu' },
    { key: 'nextProfile', label: 'Sıradaki profil kısayolu' },
    { key: 'focusPanel', label: 'Paneli öne getir kısayolu' },
    { key: 'quickNote', label: 'Hızlı not kısayolu' },
  ]

  const UPDATE_TEXT: Record<UpdateState['status'], string> = {
    idle: '',
    current: 'Güncel',
    checking: 'Denetleniyor…',
    downloading: 'İndiriliyor…',
    ready: 'Kurulmaya hazır',
    failed: 'Denetlenemedi',
    unsupported: '',
  }

  const AI_TEXT: Record<AiStatus, string> = {
    off: '',
    busy: "Claude Code'a tanıtılıyor…",
    on: 'Hazır. Şu an açık olan Claude oturumları yeniden başlatılınca görür.',
    noCli: "Bu bilgisayarda Claude Code bulunamadı. Kurduktan sonra bu ayarı kapatıp aç.",
    failed: "Claude Code'a tanıtılamadı. Kapatıp yeniden aç.",
  }

  const s = $derived(app.state.settings)

  // Taslaklar acilistaki degerle baslar; kullanici yazarken disaridan ezilmez.
  let hotkeyDraft = $state(untrack(() => ({ ...app.state.settings.hotkeys })))
  let hotkeyInvalid = $state<Record<string, boolean>>({})

  // WhatsApp yalnizca "Yeni mesaj" gonderiyorsa onizleme kapali demektir (spec 10).
  const whatsappPreviewOff = $derived(
    [...app.state.board.cards.values()].some(
      (c) => c.aumid.startsWith('5319275A.WhatsAppDesktop') && /^(Yeni mesaj|New message)$/i.test(c.lastText),
    ),
  )

  function saveHotkey(key: keyof Settings['hotkeys']) {
    const valid = isValidHotkey(hotkeyDraft[key])
    hotkeyInvalid = { ...hotkeyInvalid, [key]: !valid }
    if (valid && Object.values(hotkeyDraft).every(isValidHotkey)) app.setHotkeys({ ...hotkeyDraft })
  }

  function saveKeywords(text: string) {
    app.updateSettings({
      keywords: text
        .split(',')
        .map((k) => k.trim())
        .filter(Boolean),
    })
  }

  function saveThreshold(field: 'warnMs' | 'oldMs' | 'ttlMs', value: number, unit: number) {
    if (!Number.isFinite(value) || value <= 0) return
    app.updateSettings({ thresholds: { ...s.thresholds, [field]: Math.round(value * unit) } })
  }
  function saveSystem(field: keyof Settings['systemThresholds'], value: number) {
    if (!Number.isFinite(value) || value <= 0) return
    app.setSystemThresholds({ ...s.systemThresholds, [field]: value })
  }

  const accessOff = $derived(app.state.access === 'denied' || app.state.access === 'unspecified')
  const accessText = $derived(app.state.access === 'denied' ? 'Bildirim erişimi kapalı' : 'Bildirim erişimi henüz verilmedi')
</script>

<div class="settings">
  <header>
    <h2>Ayarlar</h2>
    <button type="button" class="link" onclick={app.closeSettings}>Kapat</button>
  </header>

  {#if accessOff || whatsappPreviewOff}
    <section>
      <h3>Kurulum</h3>
      {#if accessOff}
        <p class="row">
          <span class="muted">{accessText}</span>
          <button type="button" class="link" onclick={app.openNotificationSettings}>Çöz</button>
        </p>
      {/if}
      {#if whatsappPreviewOff}<p class="muted">WhatsApp'ta önizleme kapalı görünüyor.</p>{/if}
    </section>
  {/if}

  <section>
    <h3>Profiller</h3>
    <ProfileEditor {app} />
  </section>

  <section>
    <h3>Tema</h3>
    <div class="themes">
      {#each THEMES as t (t.id)}
        <button
          type="button"
          class="theme"
          class:selected={s.skeleton === t.id}
          style:background={SKELETONS[t.id]['--card']}
          style:color={SKELETONS[t.id]['--text']}
          style:border-radius={SKELETONS[t.id]['--radius']}
          style:font-family={SKELETONS[t.id]['--font-text']}
          onclick={() => app.setSkeleton(t.id)}>{t.name}</button
        >
      {/each}
    </div>
    <label class="check">
      <input type="checkbox" checked={s.lyricsGlow} onchange={(e) => app.updateSettings({ lyricsGlow: e.currentTarget.checked })} />
      <span>Söz kartında ışık (kapak renginde, müziğe atar)</span>
    </label>
    <BackgroundEditor {app} />
    {#if app.state.perfMode === 'normal'}
      <ThemeEditor {app} />
    {:else}
      <p class="muted">Renk editörü yalnızca normal modda açılır.</p>
    {/if}
  </section>

  <section>
    <h3>Bildirimler</h3>
    <label class="field">
      <span>Anahtar kelimeler</span>
      <input
        type="text"
        aria-label="Anahtar kelimeler"
        value={s.keywords.join(', ')}
        placeholder="Ömer, @Ömer"
        use:keyboardFocus={app.keyboard}
        onchange={(e) => saveKeywords(e.currentTarget.value)}
      />
    </label>
    <div class="inline">
      <label class="field">
        <span>Uyarı (dk)</span>
        <input type="number" min="1" value={s.thresholds.warnMs / MIN} use:keyboardFocus={app.keyboard} onchange={(e) => saveThreshold('warnMs', Number(e.currentTarget.value), MIN)} />
      </label>
      <label class="field">
        <span>Eski (sa)</span>
        <input type="number" min="1" value={s.thresholds.oldMs / HOUR} use:keyboardFocus={app.keyboard} onchange={(e) => saveThreshold('oldMs', Number(e.currentTarget.value), HOUR)} />
      </label>
      <label class="field">
        <span>Düşme (sa)</span>
        <input type="number" min="1" value={s.thresholds.ttlMs / HOUR} use:keyboardFocus={app.keyboard} onchange={(e) => saveThreshold('ttlMs', Number(e.currentTarget.value), HOUR)} />
      </label>
      <label class="field">
        <span>Akşam saati</span>
        <input
          type="number"
          min="0"
          max="23"
          value={s.eveningHour}
          use:keyboardFocus={app.keyboard}
          onchange={(e) => {
            const h = Number(e.currentTarget.value)
            if (Number.isInteger(h) && h >= 0 && h <= 23) app.updateSettings({ eveningHour: h })
          }}
        />
      </label>
    </div>
  </section>

  <section>
    <h3>Sistem ve zamanlayıcı</h3>
    <div class="inline">
      <label class="field">
        <span>CPU eşiği (%)</span>
        <input type="number" min="1" max="100" value={s.systemThresholds.cpuPct} use:keyboardFocus={app.keyboard} onchange={(e) => saveSystem('cpuPct', Number(e.currentTarget.value))} />
      </label>
      <label class="field">
        <span>CPU süresi (sn)</span>
        <input type="number" min="1" value={s.systemThresholds.cpuHoldSec} use:keyboardFocus={app.keyboard} onchange={(e) => saveSystem('cpuHoldSec', Number(e.currentTarget.value))} />
      </label>
      <label class="field">
        <span>RAM eşiği (%)</span>
        <input type="number" min="1" max="100" value={s.systemThresholds.ramPct} use:keyboardFocus={app.keyboard} onchange={(e) => saveSystem('ramPct', Number(e.currentTarget.value))} />
      </label>
      <label class="field">
        <span>GPU sıcaklığı (°C)</span>
        <input type="number" min="1" max="120" value={s.systemThresholds.gpuTempC} use:keyboardFocus={app.keyboard} onchange={(e) => saveSystem('gpuTempC', Number(e.currentTarget.value))} />
      </label>
    </div>
    <label class="field">
      <span>Hava durumu şehri (boş: kapalı)</span>
      <input type="text" maxlength="60" placeholder="ör. İstanbul" value={s.weatherCity} use:keyboardFocus={app.keyboard} onchange={(e) => app.updateSettings({ weatherCity: e.currentTarget.value.trim() })} />
    </label>
    <label class="check">
      <input type="checkbox" checked={s.timerSound} onchange={(e) => app.updateSettings({ timerSound: e.currentTarget.checked })} />
      <span>Zamanlayıcı bitince kısa ses</span>
    </label>
  </section>

  <section>
    <h3>Takvim</h3>
    <CalendarFeeds {app} />
    <label class="check">
      <input type="checkbox" checked={s.specialDays} onchange={(e) => app.updateSettings({ specialDays: e.currentTarget.checked })} />
      <span>Resmî tatiller ve özel günler</span>
    </label>
  </section>

  <section>
    <h3>Claude</h3>
    <label class="check">
      <input type="checkbox" checked={s.aiRead} onchange={(e) => app.setAi({ aiRead: e.currentTarget.checked })} />
      <span>Notlarımı ve görevlerimi görsün <small class="muted">bu bilgisayardaki Claude Code oturumları</small></span>
    </label>
    <label class="check" class:off={!s.aiRead}>
      <input type="checkbox" disabled={!s.aiRead} checked={s.aiWrite} onchange={(e) => app.setAi({ aiWrite: e.currentTarget.checked })} />
      <span>Değiştirebilsin <small class="muted">her değişikliği geri alabilirsin</small></span>
    </label>
    <label class="check" class:off={!s.aiRead}>
      <input type="checkbox" disabled={!s.aiRead} checked={s.aiDelete} onchange={(e) => app.setAi({ aiDelete: e.currentTarget.checked })} />
      <span>Not silebilsin <small class="muted">silinen not 30 gün çöp kutusunda durur</small></span>
    </label>
    {#if s.aiRead && AI_TEXT[app.state.aiStatus]}<p class="muted">{AI_TEXT[app.state.aiStatus]}</p>{/if}
    <p class="muted">Claude'un okuduğu not, o sohbetin parçası olarak Anthropic'e gider. Göndermek istemediğin notu açıp "Claude görmesin"i seç.</p>
  </section>

  <section>
    <h3>Notlar</h3>
    <TrashList {app} />
  </section>

  <section>
    <h3>Kısayol paneli</h3>
    <ShortcutsEditor {app} />
  </section>

  <section>
    <h3>Kısayollar</h3>
    {#each HOTKEYS as h (h.key)}
      <label class="field">
        <span>{h.label.replace(' kısayolu', '')}</span>
        <input
          type="text"
          aria-label={h.label}
          bind:value={hotkeyDraft[h.key]}
          use:keyboardFocus={app.keyboard}
          onchange={() => saveHotkey(h.key)}
        />
        {#if hotkeyInvalid[h.key]}
          <small class="warn">Geçersiz kısayol</small>
        {:else if !app.state.hotkeyStatus[h.key]}
          <small class="warn">Bu kısayolu başka bir program kullanıyor</small>
        {/if}
      </label>
    {/each}
  </section>

  <section>
    <h3>Başlangıç</h3>
    <label class="check">
      <input type="checkbox" checked={s.autostart} onchange={(e) => app.setAutostart(e.currentTarget.checked)} />
      <span>Windows açılınca başlat</span>
    </label>
  </section>

  <section>
    <h3>Sürüm</h3>
    <p class="row">
      <span>godbless {app.state.update.current}</span>
      {#if UPDATE_TEXT[app.state.update.status]}<span class="muted">{UPDATE_TEXT[app.state.update.status]}</span>{/if}
    </p>
    {#if app.state.update.status === 'unsupported'}
      <p class="muted">Bu kopya kurulumla yüklenmemiş, kendiliğinden güncellenmez.</p>
    {:else}
      <p class="row">
        {#if app.state.update.status === 'ready'}
          <button type="button" class="link" onclick={app.applyUpdate}>{app.state.update.next} sürümünü kur</button>
          {#if app.state.update.notes}<button type="button" class="link" onclick={app.news.next}>Neler geliyor?</button>{/if}
        {:else}
          <button type="button" class="link" onclick={app.checkUpdate}>Şimdi denetle</button>
        {/if}
      </p>
      <label class="check">
        <input type="checkbox" checked={s.autoUpdate} onchange={(e) => app.setAutoUpdate(e.currentTarget.checked)} />
        <span>Otomatik güncelle</span>
      </label>
    {/if}
    <p class="row"><button type="button" class="link" onclick={app.news.all}>Yenilikler</button></p>
  </section>
</div>

<style>
  .settings {
    display: flex;
    flex-direction: column;
    gap: 16px;
    height: 100%;
    box-sizing: border-box;
    padding: 12px max(12px, calc((100% - 640px) / 2));
    overflow-y: auto;
  }
  header {
    display: flex;
    align-items: center;
    justify-content: space-between;
  }
  h2 {
    margin: 0;
    font-size: 17px;
    font-weight: 600;
  }
  h3 {
    margin: 0 0 8px;
    color: var(--muted);
    font-size: 11px;
    font-weight: 500;
    letter-spacing: var(--label-spacing);
  }
  section {
    display: flex;
    flex-direction: column;
    gap: 8px;
  }
  .field {
    display: flex;
    flex-direction: column;
    gap: 4px;
  }
  .field > span {
    color: var(--muted);
    font-size: 11px;
  }
  .inline {
    display: grid;
    grid-template-columns: repeat(auto-fit, minmax(80px, 1fr));
    gap: 8px;
  }
  input[type='text'],
  input[type='number'] {
    min-width: 0;
    padding: 6px 8px;
    border: 1px solid color-mix(in srgb, var(--text) 20%, transparent);
    border-radius: 6px;
    background: var(--bg);
    color: var(--text);
    font: inherit;
  }
  .row {
    display: flex;
    gap: 10px;
    align-items: center;
    margin: 0;
  }
  .muted {
    margin: 0;
    color: var(--muted);
  }
  .warn {
    margin: 0;
    color: var(--warn);
  }
  .check {
    display: flex;
    align-items: center;
    gap: 8px;
  }
  .off {
    opacity: 0.55;
  }
  small.muted {
    margin-left: 6px;
    font-size: 11px;
  }
  .link {
    padding: 0;
    border: 0;
    background: transparent;
    color: var(--accent);
    font: inherit;
    cursor: pointer;
  }
  .themes {
    display: flex;
    gap: 8px;
  }
  .theme {
    flex: 1;
    padding: 12px 8px;
    border: 2px solid transparent;
    font-size: 13px;
    cursor: pointer;
  }
  .theme.selected {
    border-color: var(--accent);
  }
</style>
