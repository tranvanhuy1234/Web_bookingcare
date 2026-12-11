import { DoctorAvatar } from '../doctor/DoctorCard.jsx'
import { Link } from 'react-router-dom'
import { dateLabel } from '../../utils/dateUtils.js'
import { shortTime } from '../../utils/timeUtils.js'
import { appointmentLabels, currency } from '../../constants/appointmentStatus.js'
export function AppointmentStatusBadge({ status }) { return <span className={'appointment-status apt-status-' + status}>{appointmentLabels[status] || 'Không xác định'}</span> }
export default function AppointmentCard({ appointment: a, role = 'patient' }) {
  return <article className="appointment-card"><DoctorAvatar doctor={{ fullName: a.doctorName, avatarUrl: a.doctorAvatarUrl }} /><h2><Link to={'/' + role + '/appointments/' + a.id}>{a.appointmentCode}</Link></h2><AppointmentStatusBadge status={a.status} />
    <p>{a.doctorName} · {a.specialtyName}</p>{a.patient && <p>Bệnh nhân: {a.patient.name}</p>}<p>{dateLabel(a.workDate)} · {shortTime(a.startTime)}–{shortTime(a.endTime)}</p><strong>{currency(a.consultationFee)}</strong>
    <p><Link to={'/' + role + '/appointments/' + a.id}>Xem chi tiết{a.canCancel ? ' / hủy' : ''}{a.canReschedule ? ' / đổi lịch' : ''}</Link></p></article>
}
