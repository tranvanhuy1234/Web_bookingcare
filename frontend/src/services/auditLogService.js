import { apiClient } from './apiClient.js'
export const auditLogService = {
  getAuditLogs: (query = {}, signal) => apiClient('/admin/audit-logs?' + new URLSearchParams(Object.entries(query).filter(([, v]) => v !== '' && v != null)), { auth: true, signal }),
  getAuditLogById: (id, signal) => apiClient('/admin/audit-logs/' + id, { auth: true, signal }),
}
