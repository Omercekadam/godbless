<script lang="ts">
  import { waitLevel } from '../lib/notifications/board'
  import { priorityOf } from '../lib/notifications/rules'
  import type { ModuleSize } from '../lib/profiles/profiles'
  import type { AppState } from '../lib/state/app.svelte'
  import CardMenu from './CardMenu.svelte'
  import NotificationCard from './NotificationCard.svelte'

  // Bekleyenler (spec 6.5): hatirlatmalar → onemli → normal → "Eski" → sessiz ozeti.
  // Seritte normal kartlar boyuta gore sinirlanir (s 2, m 4, l 8); onemli kartlar hic sinirlanmaz.
  let { app, size, layout }: { app: AppState; size: ModuleSize; layout: 'strip' | 'full' } = $props()

  const CAP: Record<ModuleSize, number> = { s: 2, m: 4, l: 8 }

  const view = $derived(app.boardView())
  const reminders = $derived(app.reminderItems())
  const now = $derived(app.state.now)
  const thresholds = $derived(app.state.settings.thresholds)
  const shownNormal = $derived(layout === 'strip' ? view.normal.slice(0, CAP[size]) : view.normal)
  const hiddenCount = $derived(view.normal.length - shownNormal.length + (layout === 'strip' ? view.old.length : 0))
  const claude = $derived(app.claudeItems())
  const minutes = (since: number) => Math.max(0, Math.floor((now - since) / 60_000))
  const empty = $derived(
    claude.length +
    reminders.length + view.important.length + view.normal.length + view.old.length + view.silent.conversations === 0,
  )

  // Erisim yokken "Bekleyen bir sey yok" yaniltici olur; uyari ve "Coz" gosterilir (inceleme M9).
  const accessOff = $derived(app.state.access === 'denied' || app.state.access === 'unspecified')

  let menu = $state<{ key: string; x: number; y: number } | null>(null)

  const openMenu = (event: MouseEvent, key: string) => (menu = { key, x: event.clientX, y: event.clientY })
</script>

<section class="module">
  {#if accessOff}
    <p class="note access">
      <span>{app.state.access === 'denied' ? 'Bildirim erişimi kapalı' : 'Bildirim erişimi henüz verilmedi'}</span>
      <button type="button" class="link" onclick={app.openNotificationSettings}>Çöz</button>
    </p>
  {/if}

  <!-- Claude Code: cevap ya da izin bekleyen oturumlar (spec 7.1); oturum yeniden calisinca duser. -->
  {#each claude as s (s.id)}
    <div class="claude" data-card class:waiting={s.status === 'waiting'}>
      <span class="tag">Claude Code</span>
      <span class="claude-text">
        {#if !app.state.hidden}{`${s.project} · `}{/if}{s.status === 'waiting' ? 'izin bekliyor' : 'cevap bekliyor'}
        {#if s.since > 0}<span class="muted num"> · {minutes(s.since)} dk</span>{/if}
      </span>
      <button type="button" class="x" aria-label="Gizle" title="Gizle" onclick={() => app.dismissClaude(s)}>×</button>
    </div>
  {/each}

  {#each reminders as item (item.snooze.key)}
    {#if item.card}
      <NotificationCard
        card={item.card}
        {now}
        level={waitLevel(item.card, now, thresholds)}
        priority={priorityOf(item.card, app.state.rules)}
        hidden={app.state.hidden}
        reminder
        onOpen={app.openCard}
        onMenu={openMenu}
        onDismiss={app.dismissCard}
        icon={app.state.icons[item.card.aumid]}
      />
    {:else}
      <button type="button" class="reminder" data-card onclick={() => app.dismissCard(item.snooze.key)}>
        <span class="tag">Hatırlatma</span>
        <span>{item.snooze.conversation} · {item.snooze.app} · ertelenmişti</span>
      </button>
    {/if}
  {/each}

  {#each view.important as card (card.key)}
    <NotificationCard
      {card}
      {now}
      level={waitLevel(card, now, thresholds)}
      priority="important"
      hidden={app.state.hidden}
      onOpen={app.openCard}
      onMenu={openMenu}
      onDismiss={app.dismissCard}
      icon={app.state.icons[card.aumid]}
    />
  {/each}

  {#each shownNormal as card (card.key)}
    <NotificationCard
      {card}
      {now}
      level={waitLevel(card, now, thresholds)}
      priority="normal"
      hidden={app.state.hidden}
      onOpen={app.openCard}
      onMenu={openMenu}
      onDismiss={app.dismissCard}
      icon={app.state.icons[card.aumid]}
    />
  {/each}

  {#if hiddenCount > 0}
    <p class="more num">+{hiddenCount} daha</p>
  {/if}

  {#if layout === 'full' && view.old.length > 0}
    <h3 class="section">Eski</h3>
    {#each view.old as card (card.key)}
      <NotificationCard
        {card}
        {now}
        level="old"
        priority="normal"
        hidden={app.state.hidden}
        onOpen={app.openCard}
        onMenu={openMenu}
        onDismiss={app.dismissCard}
        icon={app.state.icons[card.aumid]}
      />
    {/each}
  {/if}

  {#if view.silent.conversations > 0}
    <p class="silent num">Sessiz: {view.silent.conversations} sohbet · {view.silent.messages} mesaj</p>
  {/if}

  {#if empty && !accessOff}
    <p class="empty">Bekleyen bir şey yok</p>
  {/if}
</section>

{#if menu}
  <CardMenu {app} cardKey={menu.key} x={menu.x} y={menu.y} onClose={() => (menu = null)} />
{/if}

<style>
  .module {
    display: flex;
    flex-direction: column;
    min-height: 0;
    overflow-y: auto;
  }
  .note,
  .more,
  .silent,
  .empty {
    margin: 0;
    padding: 6px 10px;
    color: var(--muted);
  }
  .section {
    margin: 8px 10px 2px;
    color: var(--muted);
    font-size: 11px;
    font-weight: 500;
    letter-spacing: var(--label-spacing);
  }
  .reminder {
    display: flex;
    flex-direction: column;
    align-items: flex-start;
    gap: 2px;
    padding: 8px 10px;
    border: 0;
    background: transparent;
    color: var(--text);
    font: inherit;
    text-align: left;
    cursor: pointer;
  }
  .access {
    display: flex;
    gap: 8px;
    align-items: baseline;
  }
  .link {
    padding: 0;
    border: 0;
    background: none;
    color: var(--accent);
    font: inherit;
    cursor: pointer;
  }
  .claude {
    display: flex;
    align-items: baseline;
    gap: 8px;
    padding: 8px 10px;
    border-left: 3px solid transparent;
  }
  .claude.waiting {
    border-left-color: var(--warn);
  }
  .claude-text {
    flex: 1;
    min-width: 0;
  }
  .muted {
    color: var(--muted);
  }
  .x {
    padding: 0 4px;
    border: 0;
    background: none;
    color: var(--muted);
    font: inherit;
    cursor: pointer;
    opacity: 0;
  }
  .claude:hover .x,
  .claude:focus-within .x {
    opacity: 1;
  }
  .tag {
    padding: 0 6px;
    border-radius: 4px;
    background: color-mix(in srgb, var(--accent) 20%, transparent);
    color: var(--accent);
    font-size: 11px;
  }
</style>
