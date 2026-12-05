import type { Transport } from './client'

type WebViewHost = {
  postMessage(message: string): void
  addEventListener(type: 'message', listener: (event: MessageEvent) => void): void
  removeEventListener(type: 'message', listener: (event: MessageEvent) => void): void
}

declare global {
  interface Window {
    chrome?: { webview?: WebViewHost }
  }
}

export function isInWebView(): boolean {
  return typeof window !== 'undefined' && window.chrome?.webview !== undefined
}

export function webviewTransport(): Transport {
  const host = window.chrome!.webview!
  return {
    post: (json) => host.postMessage(json),
    subscribe: (cb) => {
      const listener = (event: MessageEvent) => {
        if (typeof event.data === 'string') cb(event.data)
      }
      host.addEventListener('message', listener)
      return () => host.removeEventListener('message', listener)
    },
  }
}

// WebView2 disinda ve gelistirme modu disinda: hicbir sey yapmayan tasiyici.
export function nullTransport(): Transport {
  return { post: () => {}, subscribe: () => () => {} }
}
