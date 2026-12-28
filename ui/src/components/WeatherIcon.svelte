<script lang="ts">
  import type { Sky } from '../lib/weather/weather'

  // Hava simgeleri panelin kendi cizimidir: Windows sis emojisini dolu beyaz bir kare gibi ciziyordu.
  // Boyut yazi boyuna baglidir (1.25em).
  let { kind }: { kind: Sky } = $props()

  const CLOUD = 'M7.2 18.5a4.2 4.2 0 0 1-.5-8.37 5.6 5.6 0 0 1 10.75 1.05A3.7 3.7 0 0 1 17 18.5z'
  const HIGH = 'M7.2 14.8a4.2 4.2 0 0 1-.5-8.37A5.6 5.6 0 0 1 17.45 7.5 3.7 3.7 0 0 1 17 14.8z'
</script>

<svg class="sky" viewBox="0 0 24 24" data-kind={kind} aria-hidden="true">
  {#if kind === 'clear'}
    <circle class="sun" cx="12" cy="12" r="4.6" />
    <path class="ray" d="M12 2.5v2.4M12 19.1v2.4M2.5 12h2.4M19.1 12h2.4M5.3 5.3 7 7M17 17l1.7 1.7M5.3 18.7 7 17M17 7l1.7-1.7" />
  {:else if kind === 'partly'}
    <circle class="sun" cx="15.6" cy="8.2" r="3.7" />
    <path class="ray" d="M15.6 1.6v1.5M20.3 3.5l-1 1M22.2 8.2h-1.5M20.3 12.9l-1-1M10.9 3.5l1 1" />
    <path class="cloud" d="M6.6 20a3.8 3.8 0 0 1-.4-7.58 5 5 0 0 1 9.6.95A3.35 3.35 0 0 1 15.4 20z" />
  {:else if kind === 'cloud'}
    <path class="cloud" d={CLOUD} />
  {:else if kind === 'fog'}
    <path class="cloud" d="M7.2 12.6a4.2 4.2 0 0 1 .1-7.2 5.6 5.6 0 0 1 10.2 1.9 3.7 3.7 0 0 1 1.5 5.3z" />
    <path class="mist" d="M4 15.6h13M7 18.4h13M5 21.2h9" />
  {:else if kind === 'rain'}
    <path class="cloud" d={HIGH} />
    <path class="drop" d="m8.4 17-1.2 3.4M12.6 17l-1.2 3.4M16.8 17l-1.2 3.4" />
  {:else if kind === 'snow'}
    <path class="cloud" d={HIGH} />
    <path class="flake" d="M7.6 18.2h.01M12 18.2h.01M16.4 18.2h.01M9.8 21.2h.01M14.2 21.2h.01" />
  {:else}
    <path class="cloud" d={HIGH} />
    <path class="bolt" d="M13 13.4 9.4 18.6h2.7L11 22.4l4.2-5.4h-2.7l1.5-3.6z" />
  {/if}
</svg>

<style>
  .sky {
    width: 1.25em;
    height: 1.25em;
    vertical-align: -0.25em;
    overflow: visible;
  }
  path {
    fill: none;
    stroke-linecap: round;
    stroke-linejoin: round;
    stroke-width: 1.8;
  }
  .sun {
    fill: #f5b83d;
  }
  .ray {
    stroke: #f5b83d;
  }
  /* Bulut yazi renginden: acik ve koyu temada zeminden ayrilir. */
  .cloud {
    fill: color-mix(in srgb, var(--text) 62%, var(--card));
  }
  .mist {
    stroke: color-mix(in srgb, var(--text) 62%, var(--card));
  }
  .drop {
    stroke: #4a9de8;
  }
  .flake {
    stroke: #7cc4ee;
    stroke-width: 2.6;
  }
  .bolt {
    fill: #f5b83d;
  }
</style>
