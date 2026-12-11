import { DoctorAvatar } from '../doctor/DoctorCard.jsx'
import { Link, useNavigate, useSearchParams } from 'react-router-dom'
import { useBooking } from '../../hooks/useBooking.js'
import { dateLabel, addDays } from '../../utils/dateUtils.js'
import { shortTime } from '../../utils/timeUtils.js'
import { currency } from '../../constants/appointmentStatus.js'
export function PatientInformation({ patient }) {
  return <dl><dt>Họ tên</dt><dd>{patient.fullName}</dd><dt>Điện thoại</dt><dd>{patient.phoneNumber || 'Chưa có'}</dd><dt>Ngày sinh</dt><dd>{patient.dateOfBirth ? dateLabel(patient.dateOfBirth) : 'Chưa có'}</dd><dt>Giới tính</dt><dd>{['Nam', 'Nữ', 'Khác'][patient.gender] ?? 'Chưa có'}</dd></dl>
}
export default function BookingForm({ doctorId }) {
  const [query] = useSearchParams(), navigate = useNavigate()
  const returnTo = '/booking/' + doctorId + (query.toString() ? '?' + query.toString() : '')
  const s = useBooking(doctorId, query, a => navigate('/booking/success/' + a.id))
  if (s.loading) return <p role="status">Đang tải thông tin đặt lịch…</p>
  if (!s.doctor || !s.patient) return <section><p role="alert">{s.error || 'Không thể tải thông tin đặt lịch.'}</p><Link to="/patient/profile" state={{ returnTo }}>Hồ sơ bệnh nhân</Link><button onClick={s.reloadProfile}>Tải lại</button></section>
  const a = s.availability
  return <form className="booking-form" onSubmit={s.submit}><h1>Đặt lịch khám</h1><ol className="booking-steps" aria-label="Các bước đặt lịch">{['Chọn lịch khám', 'Thông tin bệnh nhân', 'Xác nhận'].map((name, i) => <li key={name} aria-current={s.step === i ? 'step' : undefined}>{i + 1}. {name}</li>)}</ol>
    <fieldset disabled={s.busy}><DoctorAvatar doctor={s.doctor} /><h2>{s.doctor.fullName}</h2><p>Giá hiện hành đã hiển thị: {currency(s.fee)}</p>
    {s.error && <p role="alert">{s.error}</p>}
    {s.step === 0 && <><label>Chuyên khoa<select value={s.specialtyId} onChange={e => { s.setSpecialty(e.target.value); s.setSlot('') }}>{s.doctor.specialties.map(v => <option key={v.id} value={v.id}>{v.name}</option>)}</select></label>
      <label>Từ ngày<input type="date" min={s.today} max={s.max} value={s.from} onChange={e => { if (e.target.value) s.setFrom(e.target.value) }} /></label>
      <div className="calendar-toolbar"><button type="button" disabled={s.from <= s.today} onClick={() => s.setFrom(addDays(s.from, -7) < s.today ? s.today : addDays(s.from, -7))}>Tuần trước</button><button type="button" disabled={addDays(s.from, 7) > s.max} onClick={() => s.setFrom(addDays(s.from, 7))}>Tuần sau</button><button type="button" onClick={() => { s.setSlot(''); a.reload() }}>Tải lại giờ trống</button></div>
      {a.loading ? <p role="status">Đang tải ngày khám…</p> : a.error ? <p role="alert">{a.error}</p> : !a.dates.length ? <p>Hiện tại bác sĩ chưa có khung giờ khám còn trống.</p> : <>
        <label>Ngày khám<select value={a.selectedDate} onChange={e => s.selectDate(e.target.value)}>{a.dates.map(d => <option key={d.workDate} value={d.workDate}>{dateLabel(d.workDate)}</option>)}</select></label>
        {a.slotsLoading ? <p role="status">Đang tải giờ trống…</p> : a.slotsError ? <p role="alert">{a.slotsError}</p> : <div className="slot-preview">{a.slots.map(t => <label key={t.timeSlotId} className="slot-choice"><input type="radio" name="slot" checked={String(t.timeSlotId) === String(s.slotId)} onChange={() => s.setSlot(String(t.timeSlotId))} />{shortTime(t.startTime)}–{shortTime(t.endTime)}</label>)}</div>}
      </>}
      <p>Chọn giờ chưa giữ chỗ; hệ thống sẽ kiểm tra lại khi xác nhận.</p>
    </>}
    {s.step === 1 && <><PatientInformation patient={s.patient} />{s.missing.length > 0 && <p role="alert">Cần hoàn thiện: {s.missing.join(', ')}. <Link to="/account/profile" state={{ returnTo }}>Thông tin tài khoản</Link> · <Link to="/patient/profile">Hồ sơ bệnh nhân</Link></p>}<button type="button" onClick={s.reloadProfile}>Tải lại hồ sơ</button><label>Lý do khám<textarea maxLength={1000} value={s.reason} onChange={e => s.setReason(e.target.value)} /></label></>}
    {s.step === 2 && <section aria-label="Xác nhận thông tin"><p>Chuyên khoa: {s.doctor.specialties.find(v => String(v.id) === s.specialtyId)?.name}</p><p>Ngày khám: {dateLabel(a.selectedDate)} · {s.selected && shortTime(s.selected.startTime) + '–' + shortTime(s.selected.endTime)} (giờ Việt Nam)</p><PatientInformation patient={s.patient} /><p>Lý do khám: {s.reason || 'Không có'}</p><strong>Giá khám xác nhận: {currency(s.fee)}</strong><p>Lịch mới ở trạng thái Chờ xác nhận. Patient chỉ hủy/đổi trước giờ bắt đầu ít nhất 2 giờ. Chưa bao gồm nghiệp vụ thanh toán.</p></section>}
    <div className="calendar-toolbar">{s.step > 0 && <button type="button" onClick={() => s.setStep(v => v - 1)}>Quay lại</button>}{s.step < 2 ? <button key="booking-next" type="button" onClick={s.next}>Tiếp tục</button> : <button key="booking-confirm" type="submit" disabled={!s.selected || s.missing.length > 0}>{s.busy ? 'Đang đặt lịch…' : 'Xác nhận đặt lịch'}</button>}</div>
    <Link to="/patient/appointments">Kiểm tra Lịch khám của tôi</Link>
  </fieldset></form>
}
