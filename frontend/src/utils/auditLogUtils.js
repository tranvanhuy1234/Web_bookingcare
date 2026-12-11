export function auditId(id) { return typeof id === 'string' && /^[1-9]\d{0,18}$/.test(id) && BigInt(id) <= 9223372036854775807n }
export function auditTimestamp(value) {
  if (!value) return 'Không xác định'
  const date = new Date(/(?:Z|[+-]\d\d:\d\d)$/.test(value) ? value : value + 'Z')
  return Number.isNaN(date.getTime()) ? 'Không xác định' : date.toLocaleString('vi-VN', { timeZone: 'Asia/Ho_Chi_Minh' })
}
export function auditObject(value) {
  if (value == null) return { value: null }
  try {
    const parsed = typeof value === 'string' ? JSON.parse(value) : value
    if (!parsed || typeof parsed !== 'object' || Array.isArray(parsed) || JSON.stringify(parsed).length > 16384) return { error: true }
    // Server applies entity allowlists; the UI never falls back to rendering raw malformed JSON.
    return { value: parsed }
  } catch { return { error: true } }
}
export function auditValue(value, depth = 0) {
  if (value === undefined) return 'Không có dữ liệu'
  if (value === null) return 'null'
  if (depth > 3) return 'Dữ liệu đã lược bỏ'
  if (typeof value === 'object') return Array.isArray(value) ? value.slice(0, 16).map(v => auditValue(v, depth + 1)).join(', ') : Object.entries(value).slice(0, 24).map(([k,v]) => k + ': ' + auditValue(v, depth + 1)).join('; ')
  return String(value).slice(0, 500)
}
