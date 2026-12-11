import { it, expect, vi } from 'vitest'
import { apiClient } from '../services/apiClient.js'
import { notificationService } from '../services/notificationService.js'
import { authReturnUrl } from '../utils/authReturnUrl.js'
vi.mock('../services/apiClient.js', () => ({ apiClient: vi.fn().mockResolvedValue({}) }))
it('notification writes are authenticated PATCH without automatic replay and preserve bigint strings', async () => {
  await notificationService.read('9223372036854775807'); await notificationService.readAll()
  expect(apiClient.mock.calls[0][0]).toBe('/notifications/9223372036854775807/read')
  expect(apiClient.mock.calls[1][0]).toBe('/notifications/read-all')
  for (const [, options] of apiClient.mock.calls) expect(options).toMatchObject({ auth: true, method: 'PATCH', retryOn401: false })
})
it('list keeps false and zero filters, pagination and cancellation', async () => {
  const c = new AbortController()
  await notificationService.list({ isRead: false, type: 0, pageNumber: 2, pageSize: 20, fromDate: '' }, c.signal)
  const [url, options] = apiClient.mock.calls.at(-1)
  expect(url).toContain('isRead=false'); expect(url).toContain('type=0'); expect(url).toContain('pageNumber=2'); expect(url).not.toContain('fromDate')
  expect(options).toMatchObject({ auth: true, signal: c.signal })
})
it.each(['/notifications', '/booking/20?slotId=41'])('allows safe login destination %s', path => expect(authReturnUrl(path)).toBe(path))
it.each(['//evil.test/notifications', 'https://evil.test', '/notifications/../admin', '/notifications?returnTo=https://evil.test', '/admin', '/\\evil.test'])('rejects unapproved login destination %s', path => expect(authReturnUrl(path)).toBeNull())
