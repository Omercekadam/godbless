<script lang="ts">
  import { activeProfile } from '../lib/profiles/profiles'
  import type { AppState } from '../lib/state/app.svelte'

  // Panel kosesindeki profil secici.
  let { app }: { app: AppState } = $props()

  let open = $state(false)
  const profiles = $derived(app.state.profiles!)
  const active = $derived(activeProfile(profiles))
</script>

<div class="switcher">
  <button type="button" class="current" onclick={() => (open = !open)} aria-expanded={open}>{active.name} ▾</button>
  {#if open}
    <div class="list" role="menu">
      {#each profiles.items as p (p.id)}
        <button
          type="button"
          role="menuitemradio"
          aria-checked={p.id === active.id}
          class:active={p.id === active.id}
          onclick={() => {
            app.selectProfile(p.id)
            open = false
          }}>{p.name}</button
        >
      {/each}
    </div>
  {/if}
</div>

<style>
  .switcher {
    position: relative;
  }
  button {
    border: 0;
    background: transparent;
    color: var(--muted);
    font: inherit;
    cursor: pointer;
  }
  .current {
    padding: 2px 6px;
    border-radius: 6px;
    font-size: 11px;
    letter-spacing: var(--label-spacing);
  }
  .current:hover {
    background: color-mix(in srgb, var(--text) 8%, transparent);
  }
  .list {
    position: absolute;
    right: 0;
    z-index: 5;
    display: flex;
    flex-direction: column;
    min-width: 140px;
    padding: 4px;
    border-radius: var(--radius);
    background: var(--card);
    border: 1px solid color-mix(in srgb, var(--text) 15%, transparent);
  }
  .list button {
    padding: 6px 10px;
    border-radius: 6px;
    text-align: left;
    color: var(--text);
  }
  .list button.active {
    color: var(--accent);
  }
  .list button:hover {
    background: color-mix(in srgb, var(--text) 8%, transparent);
  }
</style>
