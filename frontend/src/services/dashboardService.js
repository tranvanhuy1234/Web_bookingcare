import { apiClient } from './apiClient.js'
const roles = ['admin', 'doctor', 'patient']
export const dashboardService = {
  get: (role, query = {}, signal) => {
    if (!roles.includes(role)) return Promise.reject(new Error('Khu vực thống kê không hợp lệ.'))
    const params = new URLSearchParams(Object.entries(query).filter(([, v]) => v != null && v !== ''))
    return apiClient('/' + role + '/dashboard?' + params, { auth: true, signal })
  },
}
