import { beforeEach, expect, it, vi } from 'vitest'
import { apiClient } from '../services/apiClient.js'
import { reviewService } from '../services/reviewService.js'
import { notificationRoute } from '../utils/notificationRouteUtils.js'
vi.mock('../services/apiClient.js', () => ({ apiClient: vi.fn().mockResolvedValue({}) }))
beforeEach(() => vi.clearAllMocks())
it('all 10 writes disable replay and preserve expected version and DELETE header', async () => {
  const expectedVersion = 'A'.repeat(64)
  await reviewService.patient.create({ appointmentId: 50, rating: 1, comment: null })
  await reviewService.patient.update(100, { rating: 3, comment: 'new', expectedVersion })
  await reviewService.patient.remove(100, expectedVersion)
  await reviewService.doctor.createReply(100, { reply: 'reply', expectedVersion })
  await reviewService.doctor.updateReply(100, { reply: 'new reply', expectedVersion })
  await reviewService.doctor.removeReply(100, expectedVersion)
  for (const action of ['approve', 'reject', 'hide', 'publish']) await reviewService.admin.moderate(100, action, { expectedVersion, reason: 'policy' })
  expect(apiClient).toHaveBeenCalledTimes(10)
  for (const [, options] of apiClient.mock.calls) expect(options).toMatchObject({ auth: true, retryOn401: false })
  expect(apiClient.mock.calls[2][1].headers).toEqual({ 'X-Expected-Version': expectedVersion })
  expect(apiClient.mock.calls[5][1].headers).toEqual({ 'X-Expected-Version': expectedVersion })
  expect(apiClient.mock.calls[1][1].body.expectedVersion).toBe(expectedVersion)
})
it('all 10 reads carry AbortSignal and public endpoints do not request authentication', async () => {
  const c = new AbortController(), query = { moderationStatus: 0, hasReply: false, rating: 1, pageNumber: 2 }
  await reviewService.patient.eligibility(50, c.signal)
  for (const area of ['patient', 'doctor', 'admin']) { await reviewService[area].list(query, c.signal); await reviewService[area].detail(100, c.signal) }
  await reviewService.doctor.summary(c.signal)
  await reviewService.publicList(21, { rating: 5 }, c.signal); await reviewService.publicSummary(21, c.signal)
  expect(apiClient).toHaveBeenCalledTimes(10)
  for (const [, options] of apiClient.mock.calls) expect(options.signal).toBe(c.signal)
  expect(apiClient.mock.calls[1][0]).toContain('moderationStatus=0'); expect(apiClient.mock.calls[1][0]).toContain('hasReply=false')
  expect(apiClient.mock.calls.at(-1)[1].auth).toBe(false); expect(apiClient.mock.calls.at(-2)[1].auth).toBe(false)
})
it.each([
  ['Review.Patient', ['Patient', 'Admin'], '100', '/patient/reviews/100'],
  ['Review.Doctor', ['Doctor', 'Admin'], '100', '/doctor/reviews/100'],
  ['Review.Admin', ['Admin'], '100', '/admin/reviews/100'],
  ['Review.Patient', ['Doctor'], '100', null],
  ['Review.Patient', ['Patient'], 'https://evil.test', null],
  ['Review.Patient', ['Patient'], '2147483648', null],
  ['Review.Patient', ['Patient'], '0', null],
])('review notification routes by reference and relevant role: %s', (referenceType, roles, referenceId, route) => {
  expect(notificationRoute({ referenceType, referenceId, appointmentId: 50 }, roles)).toBe(route)
})
