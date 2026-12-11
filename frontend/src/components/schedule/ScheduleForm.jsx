import { useRef, useState } from 'react'
import { clinicToday, addDays, datesInRange, daysBetween, weekday, dateLabel } from '../../utils/dateUtils.js'
import { previewSlots } from '../../utils/timeUtils.js'
import { doctorService } from '../../services/doctorService.js'
import TimeRangeInput from './TimeRangeInput.jsx'
import TimeSlotPreview from './TimeSlotPreview.jsx'
import CatalogSelect from './CatalogSelect.jsx'
const weekdays = ['Chủ nhật', 'Thứ hai', 'Thứ ba', 'Thứ tư', 'Thứ năm', 'Thứ sáu', 'Thứ bảy']
export default function ScheduleForm({ admin = false, batch = false, add = false, onSubmit }) {
  const [today] = useState(clinicToday), [date, setDate] = useState(today), [to, setTo] = useState(today), [doctorId, setDoctor] = useState('')
  const [days, setDays] = useState([1, 2, 3, 4, 5]), [ranges, setRanges] = useState([{ startTime: '08:00', endTime: '11:30' }]), [note, setNote] = useState('')
  const [error, setError] = useState(''), [busy, setBusy] = useState(false), lock = useRef(false)
  const chosen = batch ? datesInRange(date, to).filter(d => days.includes(weekday(d))) : [date]
  async function submit(e) {
    e.preventDefault(); if (lock.current) return
    try {
      previewSlots(ranges)
      if (!add && (date < today || date > addDays(today, 90) || batch && (to < date || to > addDays(today, 90) || daysBetween(date, to) >= 31 || !chosen.length))) throw new Error('Ngày trong 90 ngày tới; batch tối đa 31 ngày và phải có ngày được chọn.')
      lock.current = true; setBusy(true); setError('')
      await onSubmit(add ? { timeRanges: ranges } : { ...(admin ? { doctorId: Number(doctorId) } : {}), ...(batch ? { fromDate: date, toDate: to, daysOfWeek: days } : { workDate: date }), timeRanges: ranges, note })
    } catch (e) { setError(e.status === 409 ? e.message + ' Hãy kiểm tra hoặc tải lại dữ liệu; yêu cầu chưa được gửi lại.' : e.message) }
    finally { setBusy(false); lock.current = false }
  }
  return <form onSubmit={submit}><fieldset disabled={busy}>{admin && !add && <CatalogSelect label="Bác sĩ" request={doctorService.adminList} value={doctorId} onChange={setDoctor} required />}
    {!add && <label>{batch ? 'Từ ngày' : 'Ngày làm việc'}<input type="date" required min={today} max={addDays(today, 90)} value={date} onChange={e => setDate(e.target.value)} /></label>}
    {batch && <><label>Đến ngày<input type="date" required min={date} max={addDays(today, 90)} value={to} onChange={e => setTo(e.target.value)} /></label><fieldset><legend>Thứ làm việc</legend>{weekdays.map((name, i) => <label key={name}><input type="checkbox" checked={days.includes(i)} onChange={() => setDays(v => v.includes(i) ? v.filter(d => d !== i) : [...v, i])} />{name}</label>)}</fieldset><p>Ngày dự kiến: {chosen.map(dateLabel).join(', ') || 'Chưa có ngày phù hợp'}</p></>}
    <TimeRangeInput ranges={ranges} onChange={setRanges} disabled={busy} /><TimeSlotPreview ranges={ranges} days={chosen.length} />
    {!add && <label>Ghi chú<textarea maxLength={500} value={note} onChange={e => setNote(e.target.value)} /></label>}
    {error && <p role="alert">{error}</p>}<button disabled={busy}>{busy ? 'Đang lưu…' : add ? 'Bổ sung khung giờ' : batch ? 'Tạo toàn bộ lịch' : 'Tạo lịch'}</button>
  </fieldset></form>
}
