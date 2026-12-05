import { createBridge } from './client'
import { mockTransport } from './mock'
import { isInWebView, nullTransport, webviewTransport } from './webview'

export type { Bridge, Transport } from './client'
export * from './types'

export const bridge = createBridge(
  isInWebView() ? webviewTransport() : import.meta.env.DEV ? mockTransport() : nullTransport(),
)
