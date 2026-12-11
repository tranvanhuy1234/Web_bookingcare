import AppointmentChatButton from '../chat/AppointmentChatButton.jsx'
import AppointmentReviewPanel from '../review/AppointmentReviewPanel.jsx'
import { useState } from 'react'
import { Link } from 'react-router-dom'
import { useAppointmentDetail } from '../../hooks/useAppointments.js'
import { dateLabel } from '../../utils/dateUtils.js'
import { shortTime } from '../../utils/timeUtils.js'
import { currency, clinicTimestamp, appointmentStatus } from '../../constants/appointmentStatus.js'
import { AppointmentStatusBadge } from './AppointmentCard.jsx'
import AppointmentActions from './AppointmentActions.jsx'
import AppointmentTimeline from './AppointmentTimeline.jsx'
export default function AppointmentDetail({ role, id, success = false }) {
  const s = useAppointmentDetail(role, id), [copied, setCopied] = useState('')
  if (s.loading) return <p role="status">Đang tải lịch hẹn…</p>
  if (s.error) return <main><p role="alert">{s.error.message}</p><button onClick={s.reload}>Tải lại</button></main>
  const a = s.data
  return <main><p><Link to={'/' + role + '/appointments'}>Lịch khám</Link> / {a.appointmentCode}</p><h1>{success ? 'Đã tạo lịch hẹn' : 'Chi tiết lịch hẹn'}</h1>
    <h2>{a.appointmentCode}</h2><AppointmentStatusBadge status={a.status} /><p>{a.doctorName} · {a.specialtyName}</p><p>{dateLabel(a.workDate)} · {shortTime(a.startTime)}–{shortTime(a.endTime)} (giờ Việt Nam)</p><strong>Giá khám đã lưu: {currency(a.consultationFee)}</strong>
    {success && <><p>{a.status === appointmentStatus.Pending ? 'Lịch mới cần bác sĩ xác nhận.' : 'Trạng thái lịch hẹn đã được cập nhật.'} Trạng thái hiện tại được lấy từ hệ thống.</p><button onClick={async () => { try { await navigator.clipboard.writeText(a.appointmentCode); setCopied('Đã sao chép mã') } catch { setCopied('Không thể sao chép; bạn có thể chọn mã phía trên.') } }}>Sao chép mã lịch hẹn</button><p role="status">{copied}</p></>}
    {a.patient && <section><h2>Bệnh nhân</h2><p>{a.patient.name} · {a.patient.phoneNumber || 'Chưa có điện thoại'}</p><p>Ngày sinh: {a.patient.dateOfBirth ? dateLabel(a.patient.dateOfBirth) : '—'} · Giới tính: {['Nam', 'Nữ', 'Khác'][a.patient.gender] ?? '—'}</p></section>}
    <p>Lý do khám: {a.reason || 'Không có'}</p>{a.cancellationReason && <p>Lý do hủy: {a.cancellationReason}</p>}
    <dl><dt>Tạo lúc</dt><dd>{clinicTimestamp(a.createdAt)}</dd><dt>Cập nhật</dt><dd>{clinicTimestamp(a.updatedAt)}</dd><dt>Xác nhận</dt><dd>{clinicTimestamp(a.confirmedAt)}</dd><dt>Hủy</dt><dd>{clinicTimestamp(a.cancelledAt)}</dd><dt>Hoàn thành</dt><dd>{clinicTimestamp(a.completedAt)}</dd></dl>
    <div className="calendar-toolbar">{a.rescheduledFromId && <Link to={'/' + role + '/appointments/' + a.rescheduledFromId}>Lịch trước</Link>}{a.rescheduledToId && <Link to={'/' + role + '/appointments/' + a.rescheduledToId}>Lịch thay thế</Link>}<button onClick={s.reload}>Tải lại lịch hẹn</button></div>
    {role === 'patient' && a.status === appointmentStatus.Completed && <AppointmentReviewPanel key={a.id} appointment={a} />}
    {['patient', 'doctor'].includes(role) && <AppointmentChatButton key={'chat-' + a.id} appointmentId={a.id} />}
    <AppointmentActions key={a.rowVersion} role={role} appointment={a} reload={s.reload} /><AppointmentTimeline key={a.rowVersion + id} role={role} id={id} />
  </main>
}
