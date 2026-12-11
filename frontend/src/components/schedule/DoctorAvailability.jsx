import { Link } from 'react-router-dom'
import { useState } from 'react'
import { useAvailableSlots } from '../../hooks/useAvailableSlots.js'
import { clinicToday, addDays, dateLabel, daysBetween } from '../../utils/dateUtils.js'
import { shortTime } from '../../utils/timeUtils.js'
export default function DoctorAvailability({ doctorId, specialties = [] }) {
  const [today] = useState(clinicToday), [from, setFrom] = useState(today)
  const to = addDays(from, Math.min(6, Math.max(0, 90 - daysBetween(today, from))))
  const [specialty, setSpecialty] = useState(() => String(specialties.find(v => v.isPrimary)?.id || specialties[0]?.id || ''))
  const s = useAvailableSlots(doctorId, from, to)
  return <section className="doctor-availability"><h2>Lịch khám</h2><p>Giờ phòng khám Việt Nam. Khung giờ hiển thị có thể thay đổi; chọn giờ chưa giữ chỗ.</p>
    <div className="calendar-toolbar"><button disabled={from <= today || s.loading} onClick={() => setFrom(d => addDays(d, -7) < today ? today : addDays(d, -7))}>7 ngày trước</button><span>{dateLabel(from)} – {dateLabel(to)}</span><button disabled={addDays(from, 7) > addDays(today, 90) || s.loading} onClick={() => setFrom(d => addDays(d, 7))}>7 ngày sau</button><button onClick={s.reload}>Tải lại</button></div>
    {specialties.length > 0 && <label>Chuyên khoa khám<select value={specialty} onChange={e => setSpecialty(e.target.value)}>{specialties.map(v => <option key={v.id} value={v.id}>{v.name}</option>)}</select></label>}
    {s.loading ? <p role="status">Đang tải lịch khám…</p> : s.error ? <p role="alert">{s.error}</p> : !s.dates.length ? <p>Hiện tại bác sĩ chưa có khung giờ khám còn trống.</p> : <>
      <label>Ngày khám<select value={s.selectedDate} onChange={e => s.selectDate(e.target.value)}>{s.dates.map(d => <option key={d.workDate} value={d.workDate}>{dateLabel(d.workDate)} · {d.availableSlotCount} giờ trống</option>)}</select></label>
      {s.slotsLoading ? <p role="status">Đang tải khung giờ…</p> : s.slotsError ? <p role="alert">{s.slotsError}</p> : !s.slots.length ? <p>Ngày đã chọn không còn khung giờ trống. Hãy tải lại lịch.</p> : <div className="slot-preview">{s.slots.map(t => specialty ? <Link key={t.timeSlotId} className="slot-choice" to={'/booking/' + doctorId + '?' + new URLSearchParams({ specialtyId: specialty, slotId: t.timeSlotId, date: s.selectedDate })}>{shortTime(t.startTime)}–{shortTime(t.endTime)} · Chọn khám</Link> : <span key={t.timeSlotId}>{shortTime(t.startTime)}–{shortTime(t.endTime)}</span>)}</div>}
    </>}
  </section>
}
