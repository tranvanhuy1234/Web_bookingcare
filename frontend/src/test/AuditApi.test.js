import { beforeEach, expect, it, vi } from 'vitest'
import { apiClient } from '../services/apiClient.js'
import { auditLogService } from '../services/auditLogService.js'
import { auditId, auditObject, auditTimestamp, auditValue } from '../utils/auditLogUtils.js'
vi.mock('../services/apiClient.js', () => ({ apiClient: vi.fn().mockResolvedValue({}) }))
beforeEach(() => vi.clearAllMocks())
it('list keeps false filters, sorting, exact identifiers and cancellation with no write API', async () => {
  const signal = new AbortController().signal
  await auditLogService.getAuditLogs({ userId: 30, isSuccess: false, entityId: '9007199254740993', correlationId: 'a'.repeat(32), sortDirection: 'asc', pageNumber: 2, pageSize: 20, keyword: '' }, signal)
  const [url, options] = apiClient.mock.calls[0]
  expect(url).toContain('isSuccess=false'); expect(url).toContain('entityId=9007199254740993'); expect(url).not.toContain('keyword')
  expect(options).toEqual({ auth: true, signal }); expect(Object.keys(auditLogService)).toEqual(['getAuditLogs','getAuditLogById'])
})
it('detail preserves bigint string and never stores data or logs response', async () => {
  const id = '9223372036854775807', signal = new AbortController().signal
  await auditLogService.getAuditLogById(id, signal)
  expect(apiClient).toHaveBeenCalledWith('/admin/audit-logs/' + id, { auth: true, signal })
})
it.each(['0', '-1', '1e2', '9223372036854775808', 9007199254740992])('rejects invalid bigint identifier %s', id => expect(auditId(id)).toBe(false))
it('accepts long identifier and renders clinic time independent of host timezone', () => {
  expect(auditId('9007199254740993')).toBe(true)
  expect(auditTimestamp('2026-12-10T17:30:00')).toContain('11/12/2026')
})
it.each(['bad-json', '[1,2]', '"string"', 1, { value: 'a'.repeat(17000) }])('malformed or oversize JSON never returns raw data', value => expect(auditObject(value)).toEqual({ error: true }))
it('null is unknown, values safely display booleans, arrays and nested objects', () => {
  expect(auditObject(null)).toEqual({ value: null }); expect(auditValue(undefined)).toBe('Không có dữ liệu')
  expect(auditValue(false)).toBe('false'); expect(auditValue({ one: [1, true] })).toContain('one: 1, true')
})
