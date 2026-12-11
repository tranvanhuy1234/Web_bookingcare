import { apiClient } from './apiClient.js'
const qs = query => new URLSearchParams(Object.entries(query).filter(([, v]) => v !== '' && v != null)).toString()
export const notificationService = {
  list: (query = {}, signal) => apiClient('/notifications?' + qs(query), { auth: true, signal }),
  detail: (id, signal) => apiClient('/notifications/' + encodeURIComponent(id), { auth: true, signal }),
  count: signal => apiClient('/notifications/unread-count', { auth: true, signal }),
  read: id => apiClient('/notifications/' + encodeURIComponent(id) + '/read', { auth: true, retryOn401: false, method: 'PATCH' }),
  readAll: () => apiClient('/notifications/read-all', { auth: true, retryOn401: false, method: 'PATCH' }),
}
