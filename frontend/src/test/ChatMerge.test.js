import { authReturnUrl } from '../utils/authReturnUrl.js'
import { expect, it } from 'vitest'
import { isMessageId, compareMessageId, mergeMessages, attachmentError } from '../utils/messageUtils.js'
import { notificationRoute } from '../utils/notificationRouteUtils.js'
import { registerChatToastPolicy, suppressChatToast } from '../services/chatToastPolicy.js'
const a = { id: '9007199254740993', senderId: 10, clientMessageId: 'g1', createdAt: '2026-12-10T01:00:00', content: 'Original' }
it.each(['0', '-1', '1e3', '9223372036854775808', 9007199254740992])('rejects invalid decimal bigint %s', id => expect(isMessageId(id)).toBe(false))
it('sorts bigint IDs without Number rounding', () => {
  expect(compareMessageId(a.id, '9007199254740992')).toBe(1)
  const b = { ...a, id: '9007199254740992', clientMessageId: 'g2' }
  expect(mergeMessages([a], [b]).map(m => m.id)).toEqual([b.id, a.id])
})
it('deduplicates optimistic and official events by sender plus GUID', () => {
  const pending = { ...a, id: 'local:g1', localStatus: 'Sending' }
  expect(mergeMessages([pending], [a, a])).toEqual([a])
  expect(mergeMessages([a], [pending])).toEqual([a])
  expect(mergeMessages([a], [{ ...a, senderId: 20, id: '9007199254740994' }])).toHaveLength(2)
})
it('late events never undo a tombstone or newer edit', () => {
  const edited = { ...a, content: 'Changed', editedAt: '2026-12-10T02:00:00Z' }, deleted = { ...edited, isDeleted: true, content: null }
  expect(mergeMessages([edited], [a])[0].content).toBe('Changed')
  expect(mergeMessages([deleted], [edited, a])[0]).toEqual(deleted)
})
it('redacts already loaded reply when target is deleted and bounds message memory', () => {
  const reply = { ...a, id: '9007199254740994', clientMessageId: 'g2', replyTo: { messageId: a.id, contentPreview: 'Original' } }
  expect(mergeMessages([a, reply], [{ ...a, isDeleted: true, content: null }])[1].replyTo).toMatchObject({ isDeleted: true, contentPreview: null })
  const rows = Array.from({ length: 500 }, (_, i) => ({ ...a, id: String(i + 1), clientMessageId: String(i) }))
  expect(mergeMessages([], rows)).toHaveLength(300)
})
it.each([['n.pdf', 1], ['n.exe', 1], ['n.png', 5 * 1024 * 1024 + 1], ['n.txt', 10 * 1024 * 1024 + 1], ['n.txt', 0]])('rejects unsupported or oversized %s', (name, size) => expect(attachmentError({ name, size })).not.toBe(''))
it('routes conversation notifications only to patient/doctor and keeps long string ID', () => {
  expect(notificationRoute({ referenceType: 'Conversation', referenceId: a.id }, ['Patient'])).toBe('/chat/' + a.id)
  expect(notificationRoute({ referenceType: 'Conversation', referenceId: a.id }, ['Admin'])).toBeNull()
  expect(notificationRoute({ referenceType: 'Conversation', referenceId: '9223372036854775808' }, ['Doctor'])).toBeNull()
})
it('toast filter cleanup cannot erase a newer session policy', () => {
  const old = registerChatToastPolicy(() => true), next = registerChatToastPolicy(id => id === a.id)
  old(); expect(suppressChatToast(a.id)).toBe(true); next(); expect(suppressChatToast(a.id)).toBe(false)
})
it.each(['/chat', '/chat/9007199254740993'])('keeps safe login return path %s', path => expect(authReturnUrl(path)).toBe(path))
it.each(['/chat/../admin', '/chat/1?returnTo=https://example.invalid', '/chat/9223372036854775808'])('rejects unsafe chat login return path %s', path => expect(authReturnUrl(path)).toBeNull())
