import { expect, it, vi } from 'vitest'
it('shares one refresh request across simultaneous callers and keeps tokens out of storage', async () => {
  vi.resetModules()
  vi.stubGlobal('fetch', vi.fn()
    .mockResolvedValueOnce(new Response(JSON.stringify({ requestToken: 'csrf' }), { headers: { 'Content-Type': 'application/json' } }))
    .mockResolvedValueOnce(new Response(JSON.stringify({ accessToken: 'synthetic', user: { roles: ['Patient'] } }), { headers: { 'Content-Type': 'application/json' } })))
  const { authService } = await import('./authService.js')
  const results = await Promise.all([authService.refresh(), authService.refresh(), authService.refresh()])
  expect(results[0]).toEqual(results[1])
  expect(fetch.mock.calls.filter(([url]) => url.endsWith('/auth/refresh'))).toHaveLength(1)
  expect(localStorage.length).toBe(0)
  expect(sessionStorage.length).toBe(0)
})
