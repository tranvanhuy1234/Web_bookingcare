import { apiClient } from './apiClient.js'
const qs = query => new URLSearchParams(Object.entries(query).filter(([, v]) => v !== '' && v != null)).toString()
const requestTimes = body => body?.timeRanges ? { ...body, timeRanges: body.timeRanges.map(r => ({
  startTime: r.startTime.length === 5 ? r.startTime + ':00' : r.startTime,
  endTime: r.endTime.length === 5 ? r.endTime + ':00' : r.endTime,
})) } : body
const portal = role => {
  const request = (path, options = {}) => apiClient('/' + role + '/schedules' + path, { auth: true, ...options, ...(options.body ? { body: requestTimes(options.body) } : {}) })
  return {
    list: (query, signal) => request('?' + qs(query), { signal }),
    detail: (id, signal) => request('/' + id, { signal }),
    create: body => request('', { method: 'POST', body }),
    batch: body => request('/batch', { method: 'POST', body }),
    update: (id, body) => request('/' + id, { method: 'PUT', body }),
    status: (id, body) => request('/' + id + '/status', { method: 'PATCH', body }),
    add: (id, body) => request('/' + id + '/slots', { method: 'POST', body }),
    remove: (id, slot) => request('/' + id + '/slots/' + slot.id + '?' + qs({ rowVersion: slot.rowVersion }), { method: 'DELETE' }),
    block: (id, slot, blockReason) => request('/' + id + '/slots/' + slot.id + '/block', { method: 'PATCH', body: { rowVersion: slot.rowVersion, blockReason } }),
    unblock: (id, slot) => request('/' + id + '/slots/' + slot.id + '/unblock', { method: 'PATCH', body: { rowVersion: slot.rowVersion } }),
    batchBlock: (id, slots, blockReason) => request('/' + id + '/slots/batch-block', { method: 'PATCH', body: { slots, blockReason } }),
    batchUnblock: (id, slots) => request('/' + id + '/slots/batch-unblock', { method: 'PATCH', body: { slots } }),
  }
}
export const scheduleService = {
  doctor: portal('doctor'), admin: portal('admin'),
  availableDates: (id, query, signal) => apiClient('/doctors/' + id + '/available-dates?' + qs(query), { signal }),
  availableSlots: (id, date, signal) => apiClient('/doctors/' + id + '/available-slots?' + qs({ date }), { signal }),
}
