import { HubConnectionBuilder, HubConnectionState, LogLevel } from '@microsoft/signalr'
import { authRuntime } from './authRuntime.js'
export const notificationEvents = ['NotificationReceived', 'NotificationRead', 'AllNotificationsRead', 'UnreadCountChanged']
export function tokenClaims(token) {
  try { const part = token.split('.')[1].replaceAll('-', '+').replaceAll('_', '/'); return JSON.parse(atob(part.padEnd(Math.ceil(part.length / 4) * 4, '='))) } catch { return null }
}
export const notificationIdentity = session => session?.user?.id == null ? '' : String(session.user.id) + ':' + (tokenClaims(session.accessToken)?.sid || '')
export function notificationHubUrl(base = import.meta.env.VITE_API_BASE_URL) {
  if (!base) throw new Error('Thiếu cấu hình Backend API.')
  return base.replace(/\/api\/?$/, '').replace(/\/$/, '') + '/hubs/notifications'
}
export function connectNotifications(options) { return connectPrivateHub(options) }
export function connectPrivateHub({ identity, onEvent, onState, onReconnect, hubPath = '/hubs/notifications', events = notificationEvents }) {
  let disposed = false
  const abort = new AbortController()
  const accessTokenFactory = async () => {
    if (disposed || authRuntime.blocked || notificationIdentity(authRuntime.session) !== identity) throw new Error('Phiên đã thay đổi.')
    const claims = tokenClaims(authRuntime.session.accessToken)
    if (!claims?.exp || claims.exp * 1000 <= Date.now() + 30000) await authRuntime.refresh()
    if (disposed || authRuntime.blocked || notificationIdentity(authRuntime.session) !== identity) throw new Error('Phiên không còn hợp lệ.')
    return authRuntime.session.accessToken
  }
  const connection = new HubConnectionBuilder().withUrl(notificationHubUrl().replace(/\/hubs\/notifications$/, hubPath), { accessTokenFactory, withCredentials: true })
    .configureLogging(LogLevel.None).withAutomaticReconnect({ nextRetryDelayInMilliseconds: ctx => {
      if (disposed || authRuntime.blocked || notificationIdentity(authRuntime.session) !== identity ||
          [401, 403].includes(ctx.retryReason?.statusCode) || ctx.previousRetryCount >= 3) return null
      return [0, 2000, 10000][ctx.previousRetryCount]
    } }).build()
  const handlers = events.map(name => {
    const handler = payload => { if (!disposed) onEvent(name, payload || {}) }
    connection.on(name, handler); return [name, handler]
  })
  connection.onreconnecting(() => { if (!disposed) onState('reconnecting') })
  connection.onreconnected(() => { if (!disposed) { onState('connected'); onReconnect() } })
  connection.onclose(() => { if (!disposed) onState('disconnected') })
  const delay = ms => new Promise(resolve => {
    const timer = setTimeout(resolve, ms)
    abort.signal.addEventListener('abort', () => { clearTimeout(timer); resolve() }, { once: true })
  })
  const start = async () => {
    for (let attempt = 0; attempt < 3 && !disposed; attempt++) {
      if (authRuntime.blocked || notificationIdentity(authRuntime.session) !== identity) return
      try {
        onState('connecting')
        if (connection.state === HubConnectionState.Disconnected) await connection.start()
        if (!disposed) { onState('connected'); onReconnect() }
        return
      } catch (e) {
        if (disposed || authRuntime.blocked || [401, 403].includes(e.statusCode)) break
        if (attempt < 2) await delay([2000, 5000][attempt])
      }
    }
    if (!disposed) onState('disconnected')
  }
  start().catch(() => { if (!disposed) onState('disconnected') })
  return {
    invoke(method, ...args) { if (disposed || connection.state !== HubConnectionState.Connected) return Promise.reject(new Error('Kết nối Chat chưa sẵn sàng.')); return connection.invoke(method, ...args) },
    async stop() { disposed = true; abort.abort(); handlers.forEach(([name, handler]) => connection.off(name, handler)); await connection.stop() },
  }
}
