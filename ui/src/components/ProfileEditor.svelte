<script lang="ts">
  import { keyboardFocus } from '../lib/actions/keyboard'
  import { MAX_PROFILES, MODULE_IDS, MODULE_NAMES, toggleModule } from '../lib/profiles/profiles'
  import type { AppState } from '../lib/state/app.svelte'

  // Profil duzenleyici (spec 5.3, 5.4): ad, mod, serit/tam, ekran, kenar, genislik; ekle/sil; oyun profili.
  let { app }: { app: AppState } = $props()

  const profiles = $derived(app.state.profiles!)
  const screens = $derived(app.state.screens)
</script>

<div class="profiles">
  {#each profiles.items as p (p.id)}
    <fieldset class="profile" class:active={p.id === profiles.activeId}>
      <legend>
        <input
          type="text"
          aria-label="Profil adı"
          value={p.name}
          maxlength="40"
          use:keyboardFocus={app.keyboard}
          onchange={(e) => {
            const name = e.currentTarget.value.trim()
            if (name) app.updateProfile(p.id, { name })
          }}
        />
      </legend>

      <div class="grid">
        <span>Mod</span>
        <select value={p.perfMode} onchange={(e) => app.updateProfile(p.id, { perfMode: e.currentTarget.value as 'game' | 'normal' })}>
          <option value="normal">Normal</option>
          <option value="game">Oyun</option>
        </select>

        <span>Düzen</span>
        <select value={p.layout} onchange={(e) => app.updateProfile(p.id, { layout: e.currentTarget.value as 'strip' | 'full' })}>
          <option value="strip">Şerit</option>
          <option value="full">Tam ekran</option>
        </select>

        <span>Ekran</span>
        <span class="row">
          <select value={p.screenId ?? ''} onchange={(e) => app.updateProfile(p.id, { screenId: e.currentTarget.value || null })}>
            {#each screens as s (s.id)}
              <option value={s.id}>Ekran {s.index} · {s.bounds.width}×{s.bounds.height}{s.primary ? ' (ana)' : ''}</option>
            {/each}
          </select>
          <button type="button" class="link" onclick={app.identify}>Ekranları tanı</button>
        </span>

        <span>Kenar</span>
        <select value={p.edge} onchange={(e) => app.updateProfile(p.id, { edge: e.currentTarget.value as 'left' | 'right' })}>
          <option value="right">Sağ</option>
          <option value="left">Sol</option>
        </select>

        <span>Genişlik</span>
        <span class="row">
          <input
            type="range"
            min="320"
            max="560"
            step="10"
            value={p.width}
            onchange={(e) => app.updateProfile(p.id, { width: Number(e.currentTarget.value) })}
          />
          <span class="num muted">{p.width}</span>
        </span>
      </div>

      <div class="modules">
        <span>Modüller</span>
        <span class="row wrap">
          {#each MODULE_IDS as id (id)}
            <label class="check">
              <input type="checkbox" checked={p.modules.some((m) => m.id === id)} onchange={() => app.updateProfile(p.id, toggleModule(p, id))} />
              <span>{MODULE_NAMES[id]}</span>
            </label>
          {/each}
        </span>
      </div>

      {#if app.state.themes.items.length > 0}
        <div class="grid">
          <span>Tema</span>
          <select value={p.themeId ?? ''} onchange={(e) => app.updateProfile(p.id, { themeId: e.currentTarget.value || null })}>
            <option value="">Genel tema</option>
            {#each app.state.themes.items as t (t.id)}<option value={t.id}>{t.name}</option>{/each}
          </select>
        </div>
      {/if}

      <div class="actions">
        <label class="check">
          <input type="radio" name="game-profile" checked={p.id === profiles.gameProfileId} onchange={() => app.setGameProfile(p.id)} />
          <span>Oyun modunda bu profil kullanılsın</span>
        </label>
        {#if profiles.items.length > 1}
          <button type="button" class="link danger" onclick={() => app.deleteProfile(p.id)}>Sil</button>
        {/if}
      </div>
    </fieldset>
  {/each}
  {#if profiles.items.length < MAX_PROFILES}
    <button type="button" class="link" onclick={app.addProfile}>Profil ekle</button>
  {:else}
    <p class="muted">En fazla {MAX_PROFILES} profil</p>
  {/if}
</div>

<style>
  .muted {
    margin: 0;
    color: var(--muted);
  }
  .modules {
    display: flex;
    flex-direction: column;
    gap: 4px;
    margin-top: 8px;
  }
  .wrap {
    flex-wrap: wrap;
    gap: 4px 12px;
  }
  .profiles {
    display: flex;
    flex-direction: column;
    gap: 10px;
  }
  .profile {
    margin: 0;
    padding: 8px 10px;
    border: 1px solid color-mix(in srgb, var(--text) 12%, transparent);
    border-radius: var(--radius);
  }
  .profile.active {
    border-color: color-mix(in srgb, var(--accent) 60%, transparent);
  }
  legend input {
    padding: 2px 6px;
    border: 0;
    background: transparent;
    color: var(--text);
    font: inherit;
    font-weight: 600;
  }
  .grid {
    display: grid;
    grid-template-columns: 80px minmax(0, 1fr);
    align-items: center;
    gap: 6px 8px;
  }
  .grid > span:nth-child(odd) {
    color: var(--muted);
  }
  .row {
    display: flex;
    align-items: center;
    gap: 8px;
    min-width: 0;
  }
  select {
    min-width: 0;
    padding: 4px 6px;
    border: 1px solid color-mix(in srgb, var(--text) 20%, transparent);
    border-radius: 6px;
    background: var(--bg);
    color: var(--text);
    font: inherit;
  }
  .actions {
    display: flex;
    justify-content: space-between;
    align-items: center;
    margin-top: 8px;
  }
  .check {
    display: flex;
    align-items: center;
    gap: 6px;
    color: var(--muted);
  }
  .profiles > .link {
    align-self: flex-start;
  }
  .row > .link {
    white-space: nowrap;
  }
  .link {
    padding: 0;
    border: 0;
    background: transparent;
    color: var(--accent);
    font: inherit;
    cursor: pointer;
  }
  .danger {
    color: var(--muted);
  }
</style>
