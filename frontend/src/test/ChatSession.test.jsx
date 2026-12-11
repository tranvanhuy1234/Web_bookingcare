import { useEffect } from 'react'
import { act, fireEvent, render, screen, waitFor } from '@testing-library/react'
import { beforeEach, expect, it, vi } from 'vitest'
import { ChatProvider } from '../context/ChatContext.jsx'
import { useChat } from '../hooks/useChat.js'
const mock = vi.hoisted(() => ({ auth: { isAuthenticated: true, isLoading: false, roles: ['Patient'], user: { id: 10 }, accessToken: 'fake' }, c: Object.fromEntries(['count','list','detail','presence','preference'].map(k => [k, vi.fn()])), m: Object.fromEntries(['list','detail','send','attachment','update','remove','read'].map(k => [k, vi.fn()])), connection: null, stop: vi.fn(), invoke: vi.fn().mockResolvedValue(), handlers: null }))
vi.mock('../hooks/useAuth.js', () => ({ useAuth: () => mock.auth }))
vi.mock('../services/conversationService.js', () => ({ conversationService: mock.c }))
vi.mock('../services/messageService.js', () => ({ messageService: mock.m }))
vi.mock('../services/chatSignalRService.js', () => ({ connectChat: handlers => { mock.handlers = handlers; return { stop: mock.stop, invoke: mock.invoke } } }))
const id = '9007199254740993', row = { id: '9007199254740994', conversationId: id, senderId: 10, clientMessageId: 'g1', content: 'Hello', createdAt: '2026-12-10T00:00:00' }
const detail = { canSend: true, conversation: { id, isMuted: false }, members: [] }
function Probe({ selected = id }) {
  const c = useChat(), { openConversation } = c
  useEffect(() => { openConversation(selected); return () => openConversation(null) }, [selected, openConversation])
  return <><output data-testid="messages">{JSON.stringify(c.messages)}</output><output data-testid="count">{c.unreadCount}</output><button onClick={() => c.sendMessage({ clientMessageId: 'g1', content: 'Hello' })}>send</button><button onClick={() => c.retryMessage(c.messages[0])}>retry</button></>
}
beforeEach(() => {
  vi.clearAllMocks(); mock.auth = { ...mock.auth, isAuthenticated: true, roles: ['Patient'] }
  mock.stop.mockResolvedValue(); mock.c.count.mockResolvedValue({ unreadCount: 7 }); mock.c.list.mockResolvedValue({ items: [] }); mock.c.detail.mockImplementation(async cid => ({ ...detail, conversation: { ...detail.conversation, id: cid } })); mock.c.presence.mockResolvedValue([])
  mock.m.list.mockResolvedValue({ items: [], hasMore: false, nextCursor: null }); mock.m.send.mockResolvedValue(row)
})
it('official send replaces optimistic item; receive event alone never marks read', async () => {
  render(<ChatProvider><Probe /></ChatProvider>); await waitFor(() => expect(mock.c.presence).toHaveBeenCalled())
  fireEvent.click(screen.getByText('send'))
  await waitFor(() => expect(JSON.parse(screen.getByTestId('messages').textContent)).toEqual([row]))
  mock.m.detail.mockResolvedValue(row); act(() => mock.handlers.onEvent('MessageReceived', { conversationId: id, messageId: row.id }))
  await waitFor(() => expect(mock.m.detail).toHaveBeenCalled()); expect(mock.m.read).not.toHaveBeenCalled(); expect(screen.getByTestId('count')).toHaveTextContent('7')
})
it('failed retry uses original GUID and does not automatically replay', async () => {
  mock.m.send.mockRejectedValueOnce(new Error('Network outcome unknown'))
  render(<ChatProvider><Probe /></ChatProvider>); await waitFor(() => expect(mock.c.presence).toHaveBeenCalled())
  fireEvent.click(screen.getByText('send')); await waitFor(() => expect(screen.getByTestId('messages')).toHaveTextContent('Failed'))
  expect(mock.m.send).toHaveBeenCalledTimes(1); fireEvent.click(screen.getByText('retry'))
  await waitFor(() => expect(mock.m.send).toHaveBeenCalledTimes(2)); expect(mock.m.send.mock.calls.map(c => c[1].clientMessageId)).toEqual(['g1','g1'])
})
it('conversation switch aborts pending write and stale completion cannot leak into new conversation', async () => {
  let resolve
  mock.m.send.mockImplementationOnce(() => new Promise(r => { resolve = r }))
  const view = render(<ChatProvider><Probe /></ChatProvider>); await waitFor(() => expect(mock.c.presence).toHaveBeenCalled())
  fireEvent.click(screen.getByText('send')); await waitFor(() => expect(mock.m.send).toHaveBeenCalled())
  const signal = mock.m.send.mock.calls[0][2]; view.rerender(<ChatProvider><Probe selected="9007199254740995" /></ChatProvider>)
  expect(signal.aborted).toBe(true); await act(async () => resolve(row)); expect(screen.getByTestId('messages')).toHaveTextContent('[]')
})
it('logout cancels requests, stops hub and clears in-memory message state', async () => {
  const view = render(<ChatProvider><Probe /></ChatProvider>); await waitFor(() => expect(mock.c.presence).toHaveBeenCalled())
  fireEvent.click(screen.getByText('send')); await waitFor(() => expect(screen.getByTestId('messages')).toHaveTextContent('Hello'))
  mock.auth = { ...mock.auth, isAuthenticated: false }; view.rerender(<ChatProvider><Probe selected={null} /></ChatProvider>)
  expect(screen.getByTestId('messages')).toHaveTextContent('[]'); expect(mock.stop).toHaveBeenCalled()
})
it('reconnect refetches visible messages so old deletions are reconciled', async () => {
  mock.m.list.mockImplementation(async (_, q) => ({ items: q.afterId ? [] : [row], hasMore: false, nextCursor: null }))
  render(<ChatProvider><Probe /></ChatProvider>); await waitFor(() => expect(screen.getByTestId('messages')).toHaveTextContent('Hello'))
  mock.m.list.mockImplementation(async (_, q) => ({ items: q.afterId ? [] : [{ ...row, content: null, isDeleted: true }], hasMore: false, nextCursor: null }))
  act(() => mock.handlers.onReconnect()); await waitFor(() => expect(screen.getByTestId('messages')).toHaveTextContent('"isDeleted":true'))
})
