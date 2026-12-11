import { apiClient } from './apiClient.js'
export const roleService = {
  getRoles: signal => apiClient('/roles', { auth: true, signal }),
  getUserRoles: (id, signal) => apiClient('/users/' + id + '/roles', { auth: true, signal }),
  assignRole: (id, roleId) => apiClient('/users/' + id + '/roles', { auth: true, method: 'POST', body: { roleId } }),
  removeRole: (id, roleId) => apiClient('/users/' + id + '/roles/' + roleId, { auth: true, method: 'DELETE' }),
}

