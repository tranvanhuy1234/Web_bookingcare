import { useRef, useState } from 'react'
import { useNavigate } from 'react-router-dom'
import Modal from '../common/Modal.jsx'
import { appointmentService } from '../../services/appointmentService.js'
import { doctorService } from '../../services/doctorService.js'
import { useProfileDetail } from '../../hooks/useProfileQueries.js'
import { useAvailableSlots } from '../../hooks/useAvailableSlots.js'
import { clinicToday, addDays, dateLabel } from '../../utils/dateUtils.js'
import { shortTime } from '../../utils/timeUtils.js'
import { currency } from '../../constants/appointmentStatus.js'
const appointmentActionLabels = { confirm: 'Xác nhận', reject: 'Từ chối', cancel: 'Hủy lịch', complete: 'Hoàn thành', 'no-show': 'Không đến', reschedule: 'Đổi lịch' }
export default function AppointmentActions({ role, appointment: a, reload }) {
  const [action, setAction] = useState(''), navigate = useNavigate()
  const allowed = [['confirm', a.canConfirm], ['reject', a.canReject], ['cancel', a.canCancel], ['complete', a.canComplete], ['no-show', a.canMarkNoShow], ['reschedule', a.canReschedule]]
  return <div className="calendar-toolbar">{allowed.filter(([, enabled]) => enabled).map(([name]) => <button key={name} onClick={() => setAction(name)}>{appointmentActionLabels[name]}</button>)}
    {action && (action === 'reschedule' ? <RescheduleAppointmentModal role={role} appointment={a} onClose={() => setAction('')} onSaved={newAppointment => navigate('/' + role + '/appointments/' + newAppointment.id)} />
      : <StatusActionModal role={role} appointment={a} action={action} onClose={() => setAction('')} onSaved={() => { setAction(''); reload() }} />)}
  </div>
}
function StatusActionModal({ role, appointment: a, action, onClose, onSaved }) {
  const [reason, setReason] = useState(''), [error, setError] = useState(''), [busy, setBusy] = useState(false), lock = useRef(false)
  const required = action === 'cancel' || action === 'reject'
  async function submit(e) {
    e.preventDefault(); if (lock.current || required && !reason.trim()) return
    lock.current = true; setBusy(true); setError('')
    try {
      await appointmentService[role].transition(a.id, action, { rowVersion: a.rowVersion, ...(action === 'cancel' ? { cancellationReason: reason.trim() } : action === 'reject' ? { reason: reason.trim() } : {}) })
      onSaved()
    } catch (e) { setError(e.status === 0 ? 'Chưa xác định kết quả. Hãy tải lại lịch hẹn trước khi thử lại.' : e.message + (e.status === 409 ? ' Vui lòng đóng hộp thoại và tải lại dữ liệu.' : '')) }
    finally { lock.current = false; setBusy(false) }
  }
  return <Modal title={appointmentActionLabels[action]} busy={busy} onClose={onClose}><p>{a.appointmentCode} · {a.doctorName} · {dateLabel(a.workDate)} · {shortTime(a.startTime)}–{shortTime(a.endTime)}</p>
    {action === 'cancel' && <p>Patient cần hủy trước giờ bắt đầu ít nhất 2 giờ. Lịch đã hủy vẫn được giữ trong lịch sử.</p>}
    <form onSubmit={submit}>{required && <label>{action === 'reject' ? 'Lý do từ chối' : 'Lý do hủy'}<textarea required maxLength={500} value={reason} disabled={busy} onChange={e => setReason(e.target.value)} /></label>}
      {error && <p role="alert">{error}</p>}<button disabled={busy || required && !reason.trim()}>Xác nhận {appointmentActionLabels[action].toLowerCase()}</button></form>
  </Modal>
}
export function RescheduleAppointmentModal({ role, appointment: a, onClose, onSaved }) {
  const [today] = useState(clinicToday), [date, setDate] = useState(today), [slot, setSlot] = useState(''), [reason, setReason] = useState('')
  const [fee, setFee] = useState(null), [busy, setBusy] = useState(false), [error, setError] = useState(''), lock = useRef(false)
  const doctor = useProfileDetail(doctorService.detail, a.doctorId), max = addDays(today, 90)
  const avail = useAvailableSlots(a.doctorId, date, addDays(date, 6) > max ? max : addDays(date, 6))
  const selected = avail.slots.find(t => String(t.timeSlotId) === slot && t.timeSlotId !== a.timeSlotId), currentFee = fee ?? doctor.data?.consultationFee
  async function submit(e) {
    e.preventDefault(); if (lock.current || !selected || !reason.trim() || currentFee == null) return
    lock.current = true; setBusy(true); setError('')
    try {
      const result = await appointmentService[role].reschedule(a.id, { newTimeSlotId: selected.timeSlotId, reason: reason.trim(), expectedConsultationFee: currentFee, rowVersion: a.rowVersion })
      onSaved(result.newAppointment)
    } catch (e) {
      if (e.problem?.errorCode === 'CONSULTATION_FEE_CHANGED') { setFee(e.problem.currentConsultationFee); setError(e.message + ' Giá mới: ' + currency(e.problem.currentConsultationFee) + '. Vui lòng xem lại và xác nhận lần nữa.') }
      else { setError(e.status === 0 ? 'Chưa xác định kết quả. Kiểm tra lịch hẹn trước khi thử lại.' : e.message); if (e.problem?.errorCode === 'TIME_SLOT_NOT_AVAILABLE') { setSlot(''); avail.reload() } }
    } finally { lock.current = false; setBusy(false) }
  }
  return <Modal title="Đổi lịch hẹn" busy={busy} onClose={onClose}><p>Lịch cũ: {a.appointmentCode} · {dateLabel(a.workDate)} {shortTime(a.startTime)} · {currency(a.consultationFee)}</p>
    <p>Giữ nguyên bác sĩ và chuyên khoa. Lịch cũ chuyển sang Đã đổi lịch; lịch mới Chờ xác nhận. Chỉ thay đổi khi toàn bộ giao dịch thành công.</p>
    {doctor.loading ? <p role="status">Đang tải giá khám…</p> : doctor.error ? <p role="alert">{doctor.error.message}</p> : <p>Giá mới xác nhận: {currency(currentFee)}</p>}
    <form onSubmit={submit}><fieldset disabled={busy}><label>Từ ngày mới<input type="date" min={today} max={max} value={date} onChange={e => { if (e.target.value) { setDate(e.target.value); setSlot('') } }} /></label>
      {avail.loading ? <p role="status">Đang tải ngày trống…</p> : avail.error ? <p role="alert">{avail.error}</p> : !avail.dates.length ? <p>Không có khung giờ trống.</p> : <>
        <label>Ngày mới<select value={avail.selectedDate} onChange={e => { avail.selectDate(e.target.value); setSlot('') }}>{avail.dates.map(d => <option key={d.workDate} value={d.workDate}>{dateLabel(d.workDate)}</option>)}</select></label>
        {avail.slotsLoading ? <p role="status">Đang tải khung giờ…</p> : avail.slotsError ? <p role="alert">{avail.slotsError}</p> : <label>Khung giờ mới<select value={slot} onChange={e => setSlot(e.target.value)}><option value="">Chọn giờ</option>{avail.slots.filter(t => t.timeSlotId !== a.timeSlotId).map(t => <option key={t.timeSlotId} value={t.timeSlotId}>{shortTime(t.startTime)}–{shortTime(t.endTime)}</option>)}</select></label>}
      </>}
      <label>Lý do đổi lịch<textarea required maxLength={1000} value={reason} onChange={e => setReason(e.target.value)} /></label>
      {error && <p role="alert">{error}</p>}<button disabled={!selected || !reason.trim() || currentFee == null}>Xác nhận đổi lịch</button>
    </fieldset></form>
  </Modal>
}
