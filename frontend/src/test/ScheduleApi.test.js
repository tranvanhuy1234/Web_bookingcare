import { it, expect, vi } from 'vitest'
import { apiClient } from '../services/apiClient.js'
import { scheduleService } from '../services/scheduleService.js'
vi.mock('../services/apiClient.js', () => ({ apiClient: vi.fn().mockResolvedValue({}) }))
it('serializes HTML time inputs using the API TimeOnly seconds format', async () => {
  await scheduleService.doctor.create({ workDate: '2026-12-10', timeRanges: [{ startTime: '08:00', endTime: '11:30' }] })
  expect(apiClient).toHaveBeenCalledWith('/doctor/schedules', expect.objectContaining({ method: 'POST', auth: true, body: { workDate: '2026-12-10', timeRanges: [{ startTime: '08:00:00', endTime: '11:30:00' }] } }))
})
it('sends delete concurrency token with proper URL encoding', async () => {
  const version = 'abcd+/EFGH='
  await scheduleService.admin.remove(30, { id: 40, rowVersion: version })
  const [url, options] = apiClient.mock.calls.at(-1)
  expect(new URL(url, 'http://preview.invalid').searchParams.get('rowVersion')).toBe(version)
  expect(options.method).toBe('DELETE')
})
