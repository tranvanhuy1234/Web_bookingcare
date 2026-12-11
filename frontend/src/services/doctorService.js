import { apiClient } from './apiClient.js'
const qs = query => new URLSearchParams(Object.entries(query).filter(([, v]) => v !== '' && v != null)).toString()
const admin = (path, options = {}) => apiClient('/admin/doctors' + path, { auth: true, ...options })
export const doctorService = {
  list: (query, signal) => apiClient('/doctors?' + qs(query), { signal }),
  detail: (id, signal) => apiClient('/doctors/' + id, { signal }),
  adminList: (query, signal) => admin('?' + qs(query), { signal }),
  adminDetail: (id, signal) => admin('/' + id, { signal }),
  create: body => admin('', { method: 'POST', body }),
  fromUser: (id, body) => admin('/from-user/' + id, { method: 'POST', body }),
  update: (id, body) => admin('/' + id, { method: 'PUT', body }),
  state: (id, action) => admin('/' + id + (action === 'delete' ? '' : '/' + action), { method: action === 'delete' ? 'DELETE' : 'PATCH' }),
  specialties: (id, signal) => admin('/' + id + '/specialties', { signal }),
  assign: (id, specialtyId) => admin('/' + id + '/specialties', { method: 'POST', body: { specialtyId } }),
  remove: (id, sid) => admin('/' + id + '/specialties/' + sid, { method: 'DELETE' }),
  primary: (id, sid) => admin('/' + id + '/specialties/' + sid + '/primary', { method: 'PATCH' }),
  me: signal => apiClient('/doctors/me', { auth: true, signal }),
  biography: body => apiClient('/doctors/me/biography', { auth: true, method: 'PATCH', body }),
}

