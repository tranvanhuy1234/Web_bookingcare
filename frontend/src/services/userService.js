import { apiClient } from './apiClient.js'
const call = (path, options = {}) => apiClient('/users' + path, { auth: true, ...options })
export const userService = {
  getCurrentProfile: signal => call('/me', { signal }),
  updateCurrentProfile: body => call('/me', { method: 'PUT', body }),
  uploadAvatar: file => { const body = new FormData(); body.append('file', file); return call('/me/avatar', { method: 'POST', body }) },
  removeAvatar: () => call('/me/avatar', { method: 'DELETE' }),
  getUsers: (query, signal) => call('?' + new URLSearchParams(Object.entries(query).filter(([,v]) => v !== '' && v != null)), { signal }),
  getUserById: (id, signal) => call('/' + id, { signal }),
  updateUser: (id, body) => call('/' + id, { method: 'PUT', body }),
  changeState: (id, action) => call('/' + id + (action === 'delete' ? '' : '/' + action), { method: action === 'delete' ? 'DELETE' : 'PATCH' }),
}
export function avatarUrl(url) {
  if (!url) return null
  if (!url.startsWith('/uploads/avatars/')) return null
  const base = import.meta.env.VITE_API_BASE_URL || '/api'
  return base.startsWith('http') ? new URL(url, base).href : url
}

