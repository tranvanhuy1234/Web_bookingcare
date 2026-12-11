import { apiClient, ApiError } from './apiClient.js'
import { authRuntime } from './authRuntime.js'

let refreshPromise = null
const channel = typeof window !== 'undefined' && 'BroadcastChannel' in window ? new BroadcastChannel('bookingcare-auth') : null
channel?.addEventListener('message', ({ data }) => {
  if (data.type === 'logout') authRuntime.clear()
  if (data.type === 'login' || data.type === 'token' && !authRuntime.blocked) authRuntime.setSession(data.session)
})
const notify = (type, session) => channel?.postMessage({ type, session })
const cookieLock = action => typeof navigator !== 'undefined' && navigator.locks
  ? navigator.locks.request('bookingcare-auth-cookie', action) : action()

export function refreshAccessToken() {
  if (authRuntime.blocked) return Promise.reject(new ApiError('Vui lòng đăng nhập lại.', 401))
  if (!refreshPromise) {
    const revision = authRuntime.revision
    refreshPromise = cookieLock(async () => {
      if (authRuntime.blocked) throw new ApiError('Vui lòng đăng nhập lại.', 401)
      if (authRuntime.revision !== revision && authRuntime.session) return authRuntime.session
      const result = await apiClient('/auth/refresh', { method: 'POST' })
      if (authRuntime.revision !== revision) throw new ApiError('Yêu cầu khôi phục đã bị thay thế.', 401)
      authRuntime.setSession(result)
      notify('token', result)
      return result
    }).catch(error => {
      if (error.status === 401) { authRuntime.clear(); notify('logout') }
      throw error
    }).finally(() => { refreshPromise = null })
  }
  return refreshPromise
}
authRuntime.configureRefresh(refreshAccessToken)
const post = (path, body, auth = false) => apiClient('/auth/' + path, { method: 'POST', body, auth })
async function signOut(all) {
  if (all) await apiClient('/auth/me', { auth: true })
  authRuntime.invalidate()
  try {
    await cookieLock(() => post(all ? 'logout-all' : 'logout', undefined, all))
  } finally { authRuntime.clear(); notify('logout') }
}
export const authService = {
  register: body => post('register', body),
  async login(body) {
    return cookieLock(async () => {
      const result = await post('login', body)
      authRuntime.setSession(result)
      notify('login', result)
      return result
    })
  },
  refresh: refreshAccessToken,
  logout: () => signOut(false),
  logoutAll: () => signOut(true),
  forgotPassword: body => post('forgot-password', body),
  async resetPassword(body) { const result = await post('reset-password', body); authRuntime.clear(); notify('logout'); return result },
  async changePassword(body) { const result = await post('change-password', body, true); authRuntime.clear(); notify('logout'); return result },
  getCurrentUser: () => apiClient('/auth/me', { auth: true }),
  getSessions: signal => apiClient('/auth/sessions', { auth: true, signal }),
  async revokeSession(session) {
    await apiClient('/auth/sessions/' + session.sessionId, { method: 'DELETE', auth: true })
    if (session.isCurrent) { authRuntime.clear(); notify('logout') }
  },
}
