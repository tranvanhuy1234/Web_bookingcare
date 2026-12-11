import { apiClient } from './apiClient.js'
const qs = query => new URLSearchParams(Object.entries(query).filter(([, v]) => v !== '' && v != null)).toString()
const portal = role => {
  const path = '/' + role + '/appointments'
  const write = (suffix, method, body) => apiClient(path + suffix, { auth: true, retryOn401: false, method, body })
  return {
    list: (query, signal) => apiClient(path + '?' + qs(query), { auth: true, signal }),
    detail: (id, signal) => apiClient(path + '/' + id, { auth: true, signal }),
    history: (id, query, signal) => apiClient(path + '/' + id + '/history?' + qs(query), { auth: true, signal }),
    ...(role === 'patient' ? { create: body => write('', 'POST', body) } : {}),
    transition: (id, action, body) => write('/' + id + '/' + action, 'PATCH', body),
    ...(role !== 'doctor' ? { reschedule: (id, body) => write('/' + id + '/reschedule', 'POST', body) } : {}),
  }
}
export const appointmentService = { patient: portal('patient'), doctor: portal('doctor'), admin: portal('admin') }
