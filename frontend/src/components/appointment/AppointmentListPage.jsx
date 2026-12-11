import { Link } from 'react-router-dom'
import { useAppointments } from '../../hooks/useAppointments.js'
import { clinicToday, dateLabel } from '../../utils/dateUtils.js'
import { shortTime } from '../../utils/timeUtils.js'
import { appointmentLabels, currency } from '../../constants/appointmentStatus.js'
import { doctorService } from '../../services/doctorService.js'
import { patientService } from '../../services/patientService.js'
import { specialtyService } from '../../services/specialtyService.js'
import CatalogSelect from '../schedule/CatalogSelect.jsx'
import Pagination from '../common/Pagination.jsx'
import AppointmentCard, { AppointmentStatusBadge } from './AppointmentCard.jsx'
export default function AppointmentListPage({ role }) {
  const s = useAppointments(role), q = s.query
  const group = q.upcoming ? 'upcoming' : q.history ? 'history' : ''
  return <main><h1>{role === 'patient' ? 'Lịch khám của tôi' : role === 'doctor' ? 'Quản lý lịch khám' : 'Quản lý lịch hẹn'}</h1>
    <div className="schedule-filters">{role !== 'patient' && <label>Tìm mã lịch hoặc tên<input value={q.keyword} onChange={e => s.change('keyword', e.target.value)} /></label>}
      <label>Trạng thái<select value={q.status ?? ''} onChange={e => s.change('status', e.target.value)}><option value="">Tất cả</option>{appointmentLabels.map((name, i) => <option key={name} value={i}>{name}</option>)}</select></label>
      <label>Nhóm lịch<select value={group} onChange={e => { s.change('upcoming', e.target.value === 'upcoming' ? true : ''); s.change('history', e.target.value === 'history' ? true : '') }}><option value="">Tất cả</option><option value="upcoming">Sắp tới</option><option value="history">Lịch sử</option></select></label>
      <label>Từ ngày khám<input type="date" value={q.fromDate || ''} onChange={e => s.change('fromDate', e.target.value)} /></label><label>Đến ngày khám<input type="date" value={q.toDate || ''} onChange={e => s.change('toDate', e.target.value)} /></label>
      {role === 'admin' && <><CatalogSelect label="Bác sĩ" activeOnly={false} request={doctorService.adminList} value={q.doctorId || ''} onChange={v => s.change('doctorId', v)} /><CatalogSelect label="Bệnh nhân" activeOnly={false} request={patientService.list} value={q.patientId || ''} onChange={v => s.change('patientId', v)} /><CatalogSelect label="Chuyên khoa" activeOnly={false} request={specialtyService.getAdminSpecialties} value={q.specialtyId || ''} onChange={v => s.change('specialtyId', v)} />
        <label>Giá từ<input type="number" min="0" step=".01" value={q.minFee || ''} onChange={e => s.change('minFee', e.target.value)} /></label><label>Giá đến<input type="number" min="0" step=".01" value={q.maxFee || ''} onChange={e => s.change('maxFee', e.target.value)} /></label></>}
      <label>Sắp xếp<select value={q.sortBy} onChange={e => s.change('sortBy', e.target.value)}><option value="AppointmentDate">Ngày giờ khám</option><option value="CreatedAt">Ngày tạo</option><option value="ConsultationFee">Giá khám</option></select></label>
      <label>Thứ tự<select value={q.sortDirection} onChange={e => s.change('sortDirection', e.target.value)}><option value="DESC">Giảm dần</option><option value="ASC">Tăng dần</option></select></label>
    </div>
    <div className="calendar-toolbar"><button onClick={() => { s.change('fromDate', clinicToday()); s.change('toDate', clinicToday()); s.change('upcoming', ''); s.change('history', '') }}>Hôm nay</button><button onClick={() => { s.change('fromDate', ''); s.change('toDate', '') }}>Bỏ lọc ngày</button><button onClick={s.reload}>Tải lại</button></div>
    {s.loading ? <p role="status">Đang tải lịch hẹn…</p> : s.error ? <p role="alert">{s.error}</p> : !s.result?.items.length ? <p>Không có lịch hẹn phù hợp.</p> : role === 'patient' ? <div className="appointment-cards">{s.result.items.map(a => <AppointmentCard key={a.id} appointment={a} role={role} />)}</div> :
      <div className="table-scroll"><table><thead><tr><th>Mã lịch</th><th>Bệnh nhân</th><th>Bác sĩ / chuyên khoa</th><th>Ngày giờ</th><th>Giá khám</th><th>Trạng thái</th><th>Thao tác</th></tr></thead><tbody>{s.result.items.map(a => <tr key={a.id}><td>{a.appointmentCode}</td><td>{a.patient?.name}</td><td>{a.doctorName} / {a.specialtyName}</td><td>{dateLabel(a.workDate)} {shortTime(a.startTime)}–{shortTime(a.endTime)}</td><td>{currency(a.consultationFee)}</td><td><AppointmentStatusBadge status={a.status} /></td><td><Link to={'/' + role + '/appointments/' + a.id}>Xem / xử lý</Link></td></tr>)}</tbody></table></div>}
    <Pagination result={s.result} disabled={s.loading} onChange={p => s.change('pageNumber', p)} itemLabel="lịch hẹn" />
  </main>
}
