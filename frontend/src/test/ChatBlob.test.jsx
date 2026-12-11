import { afterEach, expect, it, vi } from 'vitest'
import { render, screen, waitFor } from '@testing-library/react'
import { apiClient } from '../services/apiClient.js'
import { authRuntime } from '../services/authRuntime.js'
import { messageService } from '../services/messageService.js'
import { ChatContext } from '../context/chatContextValue.js'
import ImageMessage from '../components/chat/ImageMessage.jsx'
vi.mock('../services/messageService.js', () => ({ messageService: { download: vi.fn() } }))
afterEach(() => { vi.unstubAllGlobals(); vi.restoreAllMocks(); authRuntime.clear() })
it('private blob request uses latest runtime bearer token and does not pass responseType to fetch', async () => {
  authRuntime.setSession({ accessToken: 'latest-token', user: { id: 10 } })
  const blob = new Blob(['private'], { type: 'image/png' }), fetcher = vi.fn().mockResolvedValue({ ok: true, status: 200, blob: async () => blob })
  vi.stubGlobal('fetch', fetcher)
  expect(await apiClient('/chat/conversations/1/messages/2/attachment', { auth: true, responseType: 'blob' })).toBe(blob)
  expect(fetcher.mock.calls[0][1].headers.get('Authorization')).toBe('Bearer latest-token')
  expect(fetcher.mock.calls[0][1].responseType).toBeUndefined(); expect(fetcher.mock.calls[0][0]).not.toContain('access_token')
})
it('blob failures still parse JSON ProblemDetails', async () => {
  vi.stubGlobal('fetch', vi.fn().mockResolvedValue({ ok: false, status: 404, headers: new Headers({ 'content-type': 'application/problem+json' }), json: async () => ({ detail: 'Private attachment missing' }) }))
  await expect(apiClient('/chat/conversations/1/messages/2/attachment', { responseType: 'blob' })).rejects.toMatchObject({ status: 404, message: 'Private attachment missing' })
})
it('image preview aborts and revokes its object URL when another image is selected', async () => {
  const create = URL.createObjectURL, revoke = URL.revokeObjectURL
  URL.createObjectURL = vi.fn().mockReturnValue('blob:private-image'); URL.revokeObjectURL = vi.fn()
  messageService.download.mockResolvedValue(new Blob(['image']))
  const message = { id: '9007199254740993', conversationId: '9007199254740992' }, value = { previewMessageId: message.id, setPreviewMessageId: vi.fn() }
  try {
    const view = render(<ChatContext.Provider value={value}><ImageMessage message={message} /></ChatContext.Provider>)
    await screen.findByRole('img'); const signal = messageService.download.mock.calls.at(-1)[2]
    view.rerender(<ChatContext.Provider value={{ ...value, previewMessageId: '9007199254740994' }}><ImageMessage message={message} /></ChatContext.Provider>)
    expect(signal.aborted).toBe(true); await waitFor(() => expect(URL.revokeObjectURL).toHaveBeenCalledWith('blob:private-image')); expect(screen.queryByRole('img')).not.toBeInTheDocument()
  } finally { URL.createObjectURL = create; URL.revokeObjectURL = revoke }
})
