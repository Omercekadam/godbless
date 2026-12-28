<script lang="ts">
  import { autoFocus } from '../lib/actions/autoFocus'
  import { NEWS } from '../lib/news/news'
  import type { AppState } from '../lib/state/app.svelte'

  // Yenilikler: guncellemeden sonraki ilk acilista bir kez, ayarlardan her zaman; "Neler geliyor?" kurmadan once.
  let { app }: { app: AppState } = $props()

  const news = $derived(app.state.news)
  const older = $derived(news !== null && news.title === 'Yenilikler' && news.items.length < NEWS.length)
</script>

<svelte:window onkeydown={(e) => e.key === 'Escape' && app.news.close()} />

{#if news}
  <div class="backdrop" role="presentation" onclick={app.news.close}></div>
  <div class="sheet" role="dialog" aria-label={news.title}>
    <h2>{news.title}</h2>
    <div class="list">
      {#each news.items as n (n.version)}
        <section>
          <h3>godbless {n.version} {#if n.date}<span class="date">{n.date}</span>{/if}</h3>
          <ul>
            {#each n.items as i, at (at)}
              <li>{#if i.title}<strong>{i.title}</strong>{/if}<span>{i.text}</span></li>
            {/each}
          </ul>
        </section>
      {:else}
        <p class="date">Bu sürümün açıklaması yok.</p>
      {/each}
    </div>
    <footer>
      <button type="button" class="main" use:autoFocus onclick={app.news.close}>Tamam</button>
      {#if older}<button type="button" class="link" onclick={app.news.all}>Önceki sürümler</button>{/if}
    </footer>
  </div>
{/if}

<style>
  .backdrop {
    position: fixed;
    inset: 0;
    z-index: 30;
    background: color-mix(in srgb, var(--bg) 65%, transparent);
  }
  .sheet {
    position: fixed;
    z-index: 31;
    top: 50%;
    left: 50%;
    transform: translate(-50%, -50%);
    display: flex;
    flex-direction: column;
    gap: 14px;
    width: min(560px, calc(100% - 24px));
    max-height: calc(100% - 48px);
    box-sizing: border-box;
    padding: 20px 22px;
    border: 1px solid var(--accent);
    border-radius: calc(var(--radius) * 1.2);
    background: var(--bg);
    color: var(--text);
  }
  h2 {
    margin: 0;
    font-size: 22px;
    font-weight: 650;
  }
  h3 {
    display: flex;
    justify-content: space-between;
    gap: 8px;
    margin: 0 0 8px;
    font-size: 14px;
    font-weight: 600;
  }
  .date {
    margin: 0;
    color: var(--muted);
    font-weight: 400;
  }
  .list {
    display: flex;
    flex-direction: column;
    gap: 20px;
    min-height: 0;
    overflow-y: auto;
  }
  ul {
    display: flex;
    flex-direction: column;
    gap: 9px;
    margin: 0;
    padding-left: 18px;
    list-style: disc;
  }
  li strong {
    display: block;
    font-size: 15px;
    font-weight: 600;
  }
  li span {
    color: color-mix(in srgb, var(--text) 80%, transparent);
    font-size: 14px;
  }
  footer {
    display: flex;
    align-items: center;
    gap: 18px;
  }
  .main {
    padding: 8px 18px;
    border: 0;
    border-radius: calc(var(--radius) * 0.7);
    background: var(--text);
    color: var(--bg);
    font: inherit;
    font-size: 14px;
    font-weight: 600;
    cursor: pointer;
  }
  .link {
    padding: 0;
    border: 0;
    background: none;
    color: var(--text);
    font: inherit;
    font-size: 14px;
    font-weight: 550;
    text-decoration: underline;
    cursor: pointer;
  }
</style>
