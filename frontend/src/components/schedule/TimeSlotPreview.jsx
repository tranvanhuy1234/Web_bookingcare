import { previewSlots } from '../../utils/timeUtils.js'
export default function TimeSlotPreview({ ranges, days = 1 }) {
  let slots, error
  try { slots = previewSlots(ranges) } catch (e) { error = e.message }
  if (error) return <p role="alert">{error}</p>
  return <section aria-label="Xem trước khung giờ"><p>{slots.length} khung giờ/ngày · {slots.length / 2} giờ/ngày · {days} ngày · Tổng {slots.length * days} khung giờ</p><div className="slot-preview">{slots.map(s => <span key={s.startTime}>{s.startTime}–{s.endTime}</span>)}</div></section>
}
