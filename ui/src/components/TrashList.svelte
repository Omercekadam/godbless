<script lang="ts">
  import { isFull, noteTitle, TRASH_DAYS, type TaskCard } from '../lib/cards/cards'
  import type { AppState } from '../lib/state/app.svelte'

  // Cop kutusu (ayarlar): silinen notlar ve gorevler 30 gun durur.
  let { app }: { app: AppState } = $props()

  const DAY = 86_400_000
  let open = $state(false)
  let emptying = $state(false)
  const items = $derived(app.trash.items())
  const full = $derived(isFull(app.state.cards))
  const left = (c: TaskCard) => Math.max(1, Math.ceil((c.deletedAt! + TRASH_DAYS * DAY - app.state.now) / DAY))
  const label = (c: TaskCard) => (c.column === null ? noteTitle(c) : c.text)
</script>

<p class="row">
  <span>Çöp kutusu</span>
  {#if items.length === 0}
    <span class="muted">Boş. Sildiğin notlar ve görevler burada {TRASH_DAYS} gün durur.</span>
  {:else}
    <button type="button" class="link" aria-expanded={open} onclick={() => ((open = !open), (emptying = false))}>{open ? 'Gizle' : `Göster (${items.length})`}</button>
  {/if}
</p>
{#if open && items.length > 0}
  <ul>
    {#each items as c (c.id)}
      <li>
        <span class="what" title={c.text.slice(0, 400)}>{label(c)}</span>
        <span class="muted">{c.column === null ? 'Not' : 'Görev'}{c.deletedBy ? ', Claude sildi' : ''}, {left(c)} gün kaldı</span>
        <button type="button" class="link" disabled={full} title={full ? 'Pano dolu (300 kart)' : undefined} onclick={() => app.trash.restore(c.id)}>Geri al</button>
        <button type="button" class="link quiet" onclick={() => app.trash.purge(c.id)}>Kalıcı sil</button>
      </li>
    {/each}
  </ul>
  <p class="row">
    {#if emptying}
      <span>{items.length} kart kalıcı silinsin mi?</span>
      <button type="button" class="link" onclick={() => (app.trash.empty(), (open = false), (emptying = false))}>Evet, sil</button>
      <button type="button" class="link" onclick={() => (emptying = false)}>Vazgeç</button>
    {:else}
      <button type="button" class="link quiet" onclick={() => (emptying = true)}>Çöpü boşalt</button>
    {/if}
  </p>
{/if}

<style>
  .row {
    display: flex;
    gap: 10px;
    align-items: baseline;
    margin: 0;
  }
  ul {
    display: flex;
    flex-direction: column;
    gap: 6px;
    max-height: 260px;
    margin: 0;
    padding: 0;
    overflow-y: auto;
    list-style: none;
  }
  li {
    display: flex;
    gap: 12px;
    align-items: baseline;
  }
  .what {
    flex: 1;
    min-width: 0;
    overflow: hidden;
    text-overflow: ellipsis;
    white-space: nowrap;
  }
  .muted {
    color: var(--muted);
    white-space: nowrap;
  }
  .link {
    flex: none;
    padding: 0;
    border: 0;
    background: transparent;
    color: var(--accent);
    font: inherit;
    cursor: pointer;
  }
  .link:disabled {
    opacity: 0.5;
    cursor: default;
  }
  .quiet {
    color: var(--muted);
  }
</style>
