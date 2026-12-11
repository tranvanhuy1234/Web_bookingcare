import { it, expect, vi } from 'vitest'
import { apiClient } from '../services/apiClient.js'
import { appointmentService } from '../services/appointmentService.js'
vi.mock('../services/apiClient.js', () => ({ apiClient: vi.fn().mockResolvedValue({}) }))
it('all appointment writes disable authentication replay', async () => {
  await appointmentService.patient.create({ doctorId: 20 })
  await appointmentService.patient.reschedule(50, { newTimeSlotId: 41 })
  await appointmentService.doctor.transition(50, 'confirm', { rowVersion: 'token' })
  for (const [, options] of apiClient.mock.calls) expect(options).toMatchObject({ auth: true, retryOn401: false })
})
it('private reads preserve abort signal and authentication', async () => {
  const c = new AbortController()
  await appointmentService.admin.list({ status: 0, minFee: 0, keyword: 'A B' }, c.signal)
  const [url, options] = apiClient.mock.calls.at(-1)
  expect(url).toContain('status=0'); expect(url).toContain('minFee=0')
  expect(options).toMatchObject({ auth: true, signal: c.signal })
})
