import { beforeEach, expect, it, vi } from 'vitest'
import { apiClient } from '../services/apiClient.js'
import { conversationService as c } from '../services/conversationService.js'
import { messageService as m } from '../services/messageService.js'
vi.mock('../services/apiClient.js', () => ({ apiClient: vi.fn().mockResolvedValue({}) }))
beforeEach(() => vi.clearAllMocks())
const id = '9007199254740993', mid = '9223372036854775807'
it('all eighteen REST operations use private endpoints with exact string IDs', async () => {
  await c.create(50); await c.list(); await c.detail(id); await c.count(); await c.eligibility(50)
  for (const action of ['archive', 'unarchive', 'mute', 'unmute']) await c.preference(id, action)
  await m.list(id); await m.detail(id, mid); await m.send(id, { clientMessageId: 'same-guid', content: 'Hello' })
  await m.attachment(id, 'same-guid', new File(['a'], 'n.txt', { type: 'text/plain' }), mid)
  await m.update(id, mid, { content: 'Changed', expectedVersion: 'A'.repeat(64) }); await m.remove(id, mid, 'B'.repeat(64)); await m.download(id, mid); await m.read(id, mid); await c.presence(id)
  expect(apiClient).toHaveBeenCalledTimes(18)
  for (const [path, opts] of apiClient.mock.calls) { expect(path).toMatch(/^\/chat\//); expect(opts.auth).toBe(true); if (opts.method) expect(opts.retryOn401).toBe(false) }
  expect(apiClient.mock.calls.find(([,o]) => o.method === 'DELETE')).toEqual(['/chat/conversations/' + id + '/messages/' + mid, expect.objectContaining({ headers: { 'X-Expected-Version': 'B'.repeat(64) } })])
  const upload = apiClient.mock.calls.find(([p]) => p.endsWith('/attachments'))[1]
  expect(upload.body).toBeInstanceOf(FormData); expect(upload.body.get('replyToMessageId')).toBe(mid); expect(upload.headers).toBeUndefined()
  expect(apiClient.mock.calls.find(([p]) => p.endsWith('/attachment'))[1].responseType).toBe('blob')
})
it('filters retain false, cursors and AbortSignal; mutating requests also cancel', async () => {
  const signal = new AbortController().signal
  await c.list({ isArchived: false, hasUnread: false, keyword: '' }, signal)
  expect(apiClient.mock.calls[0][0]).toContain('isArchived=false'); expect(apiClient.mock.calls[0][0]).not.toContain('keyword')
  await m.list(id, { beforeId: mid }, signal); expect(apiClient.mock.calls[1][0]).toContain(mid)
  await m.send(id, {}, signal); await m.update(id, mid, {}, signal); await m.remove(id, mid, 'version', signal); await m.read(id, mid, signal); await c.preference(id, 'mute', signal)
  for (const [, o] of apiClient.mock.calls) expect(o.signal).toBe(signal)
})
