import { expect, it, vi } from 'vitest'
import { fireEvent, render, screen, waitFor } from '@testing-library/react'
import { ChatContext } from '../context/chatContextValue.js'
import MessageComposer from '../components/chat/MessageComposer.jsx'
import MessageBubble from '../components/chat/MessageBubble.jsx'
import MessageList from '../components/chat/MessageList.jsx'
const now = Date.now(), createdAt = new Date(now).toISOString()
const row = { id: '9007199254740993', senderId: 10, senderName: 'Synthetic', clientMessageId: 'g1', messageType: 0, content: '<script>plain</script>', createdAt, canEdit: true, canDelete: true }
function setup(node, overrides = {}) {
  const value = { now, detail: { canSend: true }, messages: [], userId: 10, sendMessage: vi.fn().mockResolvedValue({}), typingInput: vi.fn(), markAsRead: vi.fn(), loading: false, hasMore: false, ...overrides }
  render(<ChatContext.Provider value={value}>{node}</ChatContext.Provider>); return value
}
it('composer rejects whitespace and does not submit while IME is composing', async () => {
  const c = setup(<MessageComposer onCancelReply={() => {}} />), input = screen.getByLabelText('Tin nhắn')
  fireEvent.change(input, { target: { value: '   ' } }); fireEvent.click(screen.getByRole('button', { name: 'Gửi tin nhắn' })); expect(c.sendMessage).not.toHaveBeenCalled()
  fireEvent.change(input, { target: { value: 'Xin chào' } }); fireEvent.keyDown(input, { key: 'Enter', isComposing: true }); expect(c.sendMessage).not.toHaveBeenCalled()
  fireEvent.keyDown(input, { key: 'Enter' }); await waitFor(() => expect(c.sendMessage).toHaveBeenCalledTimes(1))
  expect(c.sendMessage.mock.calls[0][0]).toMatchObject({ content: 'Xin chào', clientMessageId: expect.any(String) })
})
it('file selection never auto sends and explicit send uses one GUID and one file', async () => {
  const c = setup(<MessageComposer onCancelReply={() => {}} />), file = new File(['hello'], 'n.txt', { type: 'text/plain' })
  fireEvent.change(screen.getByLabelText('Chọn một ảnh hoặc tài liệu'), { target: { files: [file] } }); expect(c.sendMessage).not.toHaveBeenCalled()
  fireEvent.click(screen.getByRole('button', { name: 'Gửi tin nhắn' })); await waitFor(() => expect(c.sendMessage).toHaveBeenCalledTimes(1))
  expect(c.sendMessage.mock.calls[0][0].file).toBe(file)
})
it('composer restores draft when pending limit rejects before enqueue', async () => {
  setup(<MessageComposer onCancelReply={() => {}} />, { sendMessage: vi.fn().mockRejectedValue(new Error('Pending limit')) })
  fireEvent.change(screen.getByLabelText('Tin nhắn'), { target: { value: 'Keep draft' } }); fireEvent.click(screen.getByRole('button', { name: 'Gửi tin nhắn' }))
  await screen.findByText('Pending limit'); expect(screen.getByLabelText('Tin nhắn')).toHaveValue('Keep draft')
})
it('closed conversation has no composer send controls', () => { setup(<MessageComposer />, { detail: { canSend: false } }); expect(screen.queryByRole('textbox')).not.toBeInTheDocument() })
it('message content is text, read receipt uses bigint and edit window expires', () => {
  setup(<MessageBubble message={row} />, { detail: { canSend: true, otherLastReadMessageId: '9007199254740994' }, now: now + 16 * 60000 })
  expect(screen.getByText('<script>plain</script>')).toBeInTheDocument(); expect(document.querySelector('script')).toBeNull(); expect(screen.getByText('Đã đọc')).toBeInTheDocument(); expect(screen.queryByRole('button', { name: 'Sửa' })).not.toBeInTheDocument()
})
it('tombstone has no old content, file or action', () => { setup(<MessageBubble message={{ ...row, isDeleted: true }} />); expect(screen.getByText('Tin nhắn đã được thu hồi')).toBeInTheDocument(); expect(screen.queryByText(row.content)).not.toBeInTheDocument(); expect(screen.queryByRole('button')).not.toBeInTheDocument() })
it('read receipt requires focus, actual visibility and eighty percent intersection', () => {
  let callback
  const previous = globalThis.IntersectionObserver, focus = vi.spyOn(document, 'hasFocus').mockReturnValue(false)
  globalThis.IntersectionObserver = class { constructor(fn) { callback = fn } observe() {} disconnect() {} }
  try {
    const c = setup(<MessageList onReply={() => {}} />, { messages: [row] }), target = document.querySelector('[data-message-id]')
    callback([{ target, isIntersecting: true, intersectionRatio: 1 }]); expect(c.markAsRead).not.toHaveBeenCalled()
    focus.mockReturnValue(true); callback([{ target, isIntersecting: true, intersectionRatio: 0.1 }]); expect(c.markAsRead).not.toHaveBeenCalled()
    callback([{ target, isIntersecting: true, intersectionRatio: 0.9 }]); expect(c.markAsRead).toHaveBeenCalledWith(row.id)
  } finally { globalThis.IntersectionObserver = previous; focus.mockRestore() }
})
