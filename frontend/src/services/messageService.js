import { apiClient } from './apiClient.js'
const path = id => '/chat/conversations/' + id
export const messageService = {
  list: (id, query = {}, signal) => apiClient(path(id) + '/messages?' + new URLSearchParams(Object.entries(query).filter(([, v]) => v != null)), { auth: true, signal }),
  detail: (id, messageId, signal) => apiClient(path(id) + '/messages/' + messageId, { auth: true, signal }),
  send: (id, body, signal) => apiClient(path(id) + '/messages', { auth: true, signal, retryOn401: false, method: 'POST', body }),
  attachment: (id, clientMessageId, file, replyToMessageId, signal) => {
    const body = new FormData(); body.append('clientMessageId', clientMessageId)
    if (replyToMessageId) body.append('replyToMessageId', replyToMessageId)
    body.append('file', file)
    return apiClient(path(id) + '/messages/attachments', { auth: true, signal, retryOn401: false, method: 'POST', body })
  },
  update: (id, messageId, body, signal) => apiClient(path(id) + '/messages/' + messageId, { auth: true, signal, retryOn401: false, method: 'PUT', body }),
  remove: (id, messageId, expectedVersion, signal) => apiClient(path(id) + '/messages/' + messageId, { auth: true, signal, retryOn401: false, method: 'DELETE', headers: { 'X-Expected-Version': expectedVersion } }),
  read: (id, lastReadMessageId, signal) => apiClient(path(id) + '/read', { auth: true, signal, retryOn401: false, method: 'PATCH', body: { lastReadMessageId } }),
  download: (id, messageId, signal) => apiClient(path(id) + '/messages/' + messageId + '/attachment', { auth: true, responseType: 'blob', signal }),
}
