export const isMessageId = value => typeof value === 'string' && /^[1-9]\d{0,18}$/.test(value) && BigInt(value) <= 9223372036854775807n
export function compareMessageId(a, b) { return BigInt(a) < BigInt(b) ? -1 : BigInt(a) > BigInt(b) ? 1 : 0 }
const stamp = m => (m.editedAt || m.createdAt || '').replace(/(?:Z|\+00:00)$/, '')
export function mergeMessages(current, incoming, limit = 300) {
  const rows = new Map(current.map(m => [m.senderId + ':' + m.clientMessageId, m]))
  for (const n of incoming) {
    const key = n.senderId + ':' + n.clientMessageId, old = rows.get(key)
    if (old?.isDeleted && !n.isDeleted) continue
    if (old && !old.localStatus && n.localStatus) continue
    if (old && !old.localStatus && !n.localStatus && stamp(old) > stamp(n) && !n.isDeleted) continue
    rows.set(key, n)
  }
  const result = [...rows.values()].sort((a, b) => isMessageId(a.id) && isMessageId(b.id) ? compareMessageId(a.id, b.id) : isMessageId(a.id) ? -1 : isMessageId(b.id) ? 1 : a.createdAt.localeCompare(b.createdAt))
  const targets = new Map(result.map(m => [m.id, m]))
  return result.slice(-limit).map(m => {
    const t = targets.get(m.replyTo?.messageId)
    return t ? { ...m, replyTo: { ...m.replyTo, isDeleted: t.isDeleted, contentPreview: t.isDeleted ? null : t.content?.slice(0, 120) ?? null } } : m
  })
}
export function attachmentError(file) {
  if (!file || file.size <= 0) return 'Tệp không được rỗng.'
  const ext = file.name.split('.').at(-1).toLowerCase(), image = ['jpg', 'jpeg', 'png', 'webp'].includes(ext)
  if (!image && !['docx', 'xlsx', 'txt'].includes(ext)) return 'Chỉ nhận JPG/PNG/WEBP, TXT, DOCX/XLSX. PDF chưa được hỗ trợ an toàn.'
  return file.size > (image ? 5 : 10) * 1024 * 1024 ? 'Ảnh tối đa 5 MB; tài liệu tối đa 10 MB.' : ''
}
