import { beforeEach, expect, it, vi } from 'vitest'
import { authRuntime } from '../services/authRuntime.js'
const m = vi.hoisted(() => ({ url: null, policy: null, handlers: {}, connection: { state: 'Disconnected', start: vi.fn(), stop: vi.fn(), on: vi.fn(), off: vi.fn(), onreconnecting: vi.fn(), onreconnected: vi.fn(), onclose: vi.fn() } }))
vi.mock('@microsoft/signalr', () => ({
  HubConnectionState: { Disconnected: 'Disconnected' }, LogLevel: { None: 6 },
  HubConnectionBuilder: class {
    withUrl(url, options) { m.url = { url, ...options }; return this }
    configureLogging() { return this }
    withAutomaticReconnect(policy) { m.policy = policy; return this }
    build() { return m.connection }
  },
}))
import { connectNotifications, notificationHubUrl, notificationIdentity } from '../services/signalRService.js'
const token = (sid, exp = Math.floor(Date.now() / 1000) + 900) => 'x.' + btoa(JSON.stringify({ sub: '10', sid, exp })) + '.x'
let session
beforeEach(() => {
  vi.clearAllMocks(); m.connection.start.mockResolvedValue(); m.connection.stop.mockResolvedValue()
  session = { user: { id: 10 }, accessToken: token('family-a') }; authRuntime.setSession(session)
})
it.each([['http://localhost:5000/api', 'http://localhost:5000/hubs/notifications'], ['/api', '/hubs/notifications'], ['https://example.test/api/', 'https://example.test/hubs/notifications']])('builds hub URL from %s', (base, expected) => expect(notificationHubUrl(base)).toBe(expected))
it('factory reads latest rotated token and rejects a different session family', async () => {
  const client = connectNotifications({ identity: notificationIdentity(session), onEvent: vi.fn(), onState: vi.fn(), onReconnect: vi.fn() })
  const next = token('family-a', Math.floor(Date.now() / 1000) + 1000)
  authRuntime.setSession({ ...session, accessToken: next })
  expect(await m.url.accessTokenFactory()).toBe(next)
  authRuntime.setSession({ ...session, accessToken: token('family-b') })
  await expect(m.url.accessTokenFactory()).rejects.toThrow()
  await client.stop(); expect(m.connection.off).toHaveBeenCalledTimes(4)
})
it('refreshes through existing auth runtime before an expiring token is used', async () => {
  session.accessToken = token('family-a', 1); authRuntime.setSession(session)
  const refresh = vi.fn(async () => authRuntime.setSession({ ...session, accessToken: token('family-a') }))
  authRuntime.configureRefresh(refresh)
  const c = connectNotifications({ identity: notificationIdentity(session), onEvent: vi.fn(), onState: vi.fn(), onReconnect: vi.fn() })
  await m.url.accessTokenFactory(); expect(refresh).toHaveBeenCalledTimes(1); await c.stop()
})
it('bounds reconnect attempts and stops authorization failures and logout', async () => {
  const c = connectNotifications({ identity: notificationIdentity(session), onEvent: vi.fn(), onState: vi.fn(), onReconnect: vi.fn() })
  expect(m.policy.nextRetryDelayInMilliseconds({ previousRetryCount: 3 })).toBeNull()
  expect(m.policy.nextRetryDelayInMilliseconds({ previousRetryCount: 0, retryReason: { statusCode: 401 } })).toBeNull()
  expect(m.policy.nextRetryDelayInMilliseconds({ previousRetryCount: 0, retryReason: { statusCode: 403 } })).toBeNull()
  authRuntime.clear()
  expect(m.policy.nextRetryDelayInMilliseconds({ previousRetryCount: 0 })).toBeNull()
  await expect(m.url.accessTokenFactory()).rejects.toThrow(); await c.stop()
})
