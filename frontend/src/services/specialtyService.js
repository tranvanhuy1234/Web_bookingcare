import { apiClient } from './apiClient.js'
const queryString = query => new URLSearchParams(Object.entries(query).filter(([, value]) => value !== '' && value != null)).toString()
const adminCall = (path, options = {}) => apiClient('/admin/specialties' + path, { auth: true, ...options })
export const specialtyService = {
  getPublicSpecialties: (query, signal) => apiClient('/specialties?' + queryString(query), { signal }),
  getBySlug: (slug, signal) => apiClient('/specialties/' + encodeURIComponent(slug), { signal }),
  getAdminSpecialties: (query, signal) => adminCall('?' + queryString(query), { signal }),
  getById: (id, signal) => adminCall('/' + id, { signal }),
  create: body => adminCall('', { method: 'POST', body }),
  update: (id, body) => adminCall('/' + id, { method: 'PUT', body }),
  changeState: (id, action) => adminCall('/' + id + (action === 'delete' ? '' : '/' + action), { method: action === 'delete' ? 'DELETE' : 'PATCH' }),
  uploadImage: (id, file) => { const body = new FormData(); body.append('file', file); return adminCall('/' + id + '/image', { method: 'POST', body }) },
  removeImage: id => adminCall('/' + id + '/image', { method: 'DELETE' }),
}
export function specialtyImageUrl(url) {
  if (!url?.startsWith('/uploads/specialties/')) return null
  const base = import.meta.env.VITE_API_BASE_URL || '/api'
  return base.startsWith('http') ? new URL(url, base).href : url
}

