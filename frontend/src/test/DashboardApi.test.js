import { beforeEach, expect, it, vi } from 'vitest'
import { apiClient } from '../services/apiClient.js'
import { dashboardService } from '../services/dashboardService.js'
vi.mock('../services/apiClient.js', () => ({ apiClient: vi.fn().mockResolvedValue({}) }))
beforeEach(() => vi.clearAllMocks())
it.each(['admin','doctor','patient'])('uses authenticated read-only %s endpoint with filters and cancellation', async role => {
  const signal = new AbortController().signal
  await dashboardService.get(role, { fromDate: '2026-12-01', toDate: '2026-12-11', groupBy: 'month' }, signal)
  const [url, options] = apiClient.mock.calls[0]
  expect(url).toBe('/' + role + '/dashboard?fromDate=2026-12-01&toDate=2026-12-11&groupBy=month')
  expect(options).toEqual({ auth: true, signal })
})
it.each(['guest','../admin','Admin','doctor?userId=1'])('rejects unapproved role %s without network request', async role => {
  await expect(dashboardService.get(role)).rejects.toThrow(); expect(apiClient).not.toHaveBeenCalled()
})
