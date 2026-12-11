import { apiClient } from './apiClient.js'
const qs = q => new URLSearchParams(Object.entries(q).filter(([, v]) => v !== '' && v != null)).toString()
export const conversationService = {
  eligibility: (id, signal) => apiClient('/chat/appointments/' + id + '/eligibility', { auth: true, signal }),
  create: appointmentId => apiClient('/chat/conversations', { auth: true, retryOn401: false, method: 'POST', body: { appointmentId } }),
  list: (q = {}, signal) => apiClient('/chat/conversations?' + qs(q), { auth: true, signal }),
  detail: (id, signal) => apiClient('/chat/conversations/' + id, { auth: true, signal }),
  count: signal => apiClient('/chat/conversations/unread-count', { auth: true, signal }),
  presence: (id, signal) => apiClient('/chat/conversations/' + id + '/presence', { auth: true, signal }),
  preference: (id, action, signal) => apiClient('/chat/conversations/' + id + '/' + action, { auth: true, retryOn401: false, method: 'PATCH', signal }),
}
