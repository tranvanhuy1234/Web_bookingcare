import { apiClient } from './apiClient.js'
const qs = q => new URLSearchParams(Object.entries(q).filter(([, v]) => v !== '' && v != null)).toString()
const admin = (path, options = {}) => apiClient('/admin/patients' + path, { auth: true, ...options })
export const patientService = {
  list: (query, signal) => admin('?' + qs(query), { signal }),
  detail: (id, signal) => admin('/' + id, { signal }),
  create: body => admin('', { method: 'POST', body }),
  fromUser: (id, body) => admin('/from-user/' + id, { method: 'POST', body }),
  update: (id, body) => admin('/' + id, { method: 'PUT', body }),
  state: (id, action) => admin('/' + id + '/' + action, { method: 'PATCH' }),
  me: signal => apiClient('/patients/me', { auth: true, signal }),
  updateMe: body => apiClient('/patients/me', { auth: true, method: 'PUT', body }),
}

