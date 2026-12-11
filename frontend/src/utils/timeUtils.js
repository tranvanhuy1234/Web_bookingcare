export const shortTime = value => value.slice(0, 5)
const minutes = value => {
  if (!/^\d{2}:\d{2}(:00)?$/.test(value)) throw new Error('Giờ phải đúng mốc 00/30, không có giây.')
  const [h, m] = value.split(':').map(Number)
  if (h > 23 || m > 59 || m % 30 !== 0) throw new Error('Giờ phải đúng mốc 00/30.')
  return h * 60 + m
}
const time = value => String(Math.floor(value / 60)).padStart(2, '0') + ':' + String(value % 60).padStart(2, '0')
export function previewSlots(ranges) {
  if (!ranges.length || ranges.length > 32) throw new Error('Cần 1–32 khoảng giờ.')
  const sorted = ranges.map(r => ({ start: minutes(r.startTime), end: minutes(r.endTime) })).sort((a, b) => a.start - b.start)
  sorted.forEach((r, i) => {
    if (r.start >= r.end || r.start < 360 || r.end > 1320) throw new Error('Giờ làm việc từ 06:00 đến 22:00, không qua đêm.')
    if (i && r.start < sorted[i - 1].end) throw new Error('Các khoảng giờ bị giao nhau.')
  })
  return sorted.flatMap(r => Array.from({ length: (r.end - r.start) / 30 }, (_, i) => ({ startTime: time(r.start + i * 30), endTime: time(r.start + (i + 1) * 30) })))
}
export const slotLabels = { Available: 'Còn trống', Booked: 'Đã có lịch hẹn', Blocked: 'Bị khóa', Expired: 'Đã qua', Unavailable: 'Không khả dụng' }
