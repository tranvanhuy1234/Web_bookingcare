import { useAppointmentHistory } from '../../hooks/useAppointments.js'
import { appointmentLabels, clinicTimestamp } from '../../constants/appointmentStatus.js'
import Pagination from '../common/Pagination.jsx'
export default function AppointmentTimeline({ role, id }) {
  const s = useAppointmentHistory(role, id)
  return <section><h2>Lịch sử trạng thái</h2>{s.loading ? <p role="status">Đang tải lịch sử…</p> : s.error ? <p role="alert">{s.error}</p> : !s.result?.items.length ? <p>Chưa có lịch sử trạng thái.</p> : <ol className="appointment-timeline">{s.result.items.map(h => <li key={h.id}><strong>{h.oldStatus == null ? 'Tạo mới' : appointmentLabels[h.oldStatus]} → {appointmentLabels[h.newStatus]}</strong><p>{clinicTimestamp(h.changedAt)} · {h.changedBy}</p>{h.note && <p>{h.note}</p>}</li>)}</ol>}
    <Pagination result={s.result} disabled={s.loading} onChange={p => s.change('pageNumber', p)} itemLabel="thay đổi" />
  </section>
}
