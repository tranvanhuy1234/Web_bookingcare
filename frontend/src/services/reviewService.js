import { apiClient } from './apiClient.js'
const qs = q => new URLSearchParams(Object.entries(q).filter(([, v]) => v !== '' && v != null)).toString()
const get = (path, signal, auth = true) => apiClient(path, { auth, signal })
const write = (path, method, body, headers) => apiClient(path, { auth: true, retryOn401: false, method, body, headers })
const area = role => ({
  list: (q = {}, signal) => get('/' + role + '/reviews?' + qs(q), signal),
  detail: (id, signal) => get('/' + role + '/reviews/' + encodeURIComponent(id), signal),
})
export const reviewService = {
  patient: {
    ...area('patient'),
    eligibility: (id, signal) => get('/patient/appointments/' + encodeURIComponent(id) + '/review-eligibility', signal),
    create: body => write('/patient/reviews', 'POST', body),
    update: (id, body) => write('/patient/reviews/' + id, 'PUT', body),
    remove: (id, expectedVersion) => write('/patient/reviews/' + id, 'DELETE', undefined, { 'X-Expected-Version': expectedVersion }),
  },
  doctor: {
    ...area('doctor'),
    summary: signal => get('/doctor/reviews/summary', signal),
    createReply: (id, body) => write('/doctor/reviews/' + id + '/reply', 'POST', body),
    updateReply: (id, body) => write('/doctor/reviews/' + id + '/reply', 'PUT', body),
    removeReply: (id, expectedVersion) => write('/doctor/reviews/' + id + '/reply', 'DELETE', undefined, { 'X-Expected-Version': expectedVersion }),
  },
  admin: {
    ...area('admin'),
    moderate: (id, action, body) => write('/admin/reviews/' + id + '/' + action, 'PATCH', body),
  },
  publicList: (id, q = {}, signal) => get('/doctors/' + id + '/reviews?' + qs(q), signal, false),
  publicSummary: (id, signal) => get('/doctors/' + id + '/rating-summary', signal, false),
}
