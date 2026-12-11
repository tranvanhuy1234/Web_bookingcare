import { beforeEach, describe, expect, it, vi } from 'vitest'
import { apiClient } from './apiClient.js'
import { authRuntime } from './authRuntime.js'
const json = (data, status = 200, headers = {}) => new Response(JSON.stringify(data), { status, headers: { 'Content-Type': 'application/json', ...headers } })
beforeEach(() => { vi.stubGlobal('fetch', vi.fn()); authRuntime.setSession({ accessToken: 'synthetic-access', user: { roles: ['Patient'] } }) })
describe('Fetch client', () => {
  it('parses JSON and defaults to a public request', async () => {
    fetch.mockResolvedValue(json({ status: 'Healthy' }))
    expect(await apiClient('/health')).toEqual({ status: 'Healthy' })
    expect(new Headers(fetch.mock.calls[0][1].headers).has('Authorization')).toBe(false)
  })
  it('handles response 204 and sends CSRF for state changes', async () => {
    fetch.mockResolvedValueOnce(json({ requestToken: 'synthetic-csrf' })).mockResolvedValueOnce(new Response(null, { status: 204 }))
    expect(await apiClient('/auth/logout', { method: 'POST' })).toBeNull()
    expect(new Headers(fetch.mock.calls[1][1].headers).get('X-CSRF-TOKEN')).toBe('synthetic-csrf')
    expect(fetch.mock.calls[1][1].credentials).toBe('include')
  })
  it.each([400, 403, 429])('preserves HTTP %s and safe ProblemDetails', async status => {
    fetch.mockResolvedValue(json({ detail: 'Thông báo an toàn', errors: { email: ['Sai định dạng'] } }, status))
    await expect(apiClient('/example')).rejects.toMatchObject({ status, message: 'Thông báo an toàn' })
  })
  it('distinguishes network failures from HTTP errors', async () => {
    fetch.mockRejectedValue(new TypeError('Network'))
    await expect(apiClient('/health')).rejects.toMatchObject({ status: 0 })
  })
  it('passes cancellation without converting it to a connection failure', async () => {
    fetch.mockRejectedValue(new DOMException('Aborted', 'AbortError'))
    await expect(apiClient('/health', { signal: new AbortController().signal })).rejects.toMatchObject({ name: 'AbortError' })
  })
  it('retries an authentication challenge once with a new in-memory token', async () => {
    authRuntime.configureRefresh(async () => authRuntime.setSession({ accessToken: 'new-synthetic-access' }))
    fetch.mockResolvedValueOnce(json({}, 401, { 'WWW-Authenticate': 'Bearer' })).mockResolvedValueOnce(json({ ok: true }))
    expect(await apiClient('/auth/me', { auth: true })).toEqual({ ok: true })
    expect(new Headers(fetch.mock.calls[1][1].headers).get('Authorization')).toBe('Bearer new-synthetic-access')
  })
  it('does not retry public authentication failures', async () => {
    fetch.mockResolvedValue(json({ detail: 'Sai thông tin' }, 401, { 'WWW-Authenticate': 'Bearer' }))
    await expect(apiClient('/public')).rejects.toMatchObject({ status: 401 })
    expect(fetch).toHaveBeenCalledTimes(1)
  })
  it('does not loop if the retried request is still unauthorized', async () => {
    authRuntime.configureRefresh(async () => {})
    fetch.mockResolvedValue(json({}, 401, { 'WWW-Authenticate': 'Bearer' }))
    await expect(apiClient('/auth/me', { auth: true })).rejects.toMatchObject({ status: 401 })
    expect(fetch).toHaveBeenCalledTimes(2)
  })
})
