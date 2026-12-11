import { useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { useCalendar, useSchedules, useAdminSchedules } from '../../hooks/useSchedules.js'
import { scheduleService } from '../../services/scheduleService.js'
import { doctorService } from '../../services/doctorService.js'
import { specialtyService } from '../../services/specialtyService.js'
import { dateLabel } from '../../utils/dateUtils.js'
import Modal from '../common/Modal.jsx'
import Pagination from '../common/Pagination.jsx'
import ScheduleForm from './ScheduleForm.jsx'
import ScheduleCalendar from './ScheduleCalendar.jsx'
import CatalogSelect from './CatalogSelect.jsx'
export function CreateScheduleButtons({ admin, reload }) {
  const [mode, setMode] = useState(''), [busy, setBusy] = useState(false), navigate = useNavigate(), api = admin ? scheduleService.admin : scheduleService.doctor
  return <><div className="calendar-toolbar"><button onClick={() => setMode('day')}>Tạo lịch một ngày</button><button onClick={() => setMode('batch')}>Tạo lịch nhiều ngày</button></div>
    {mode && <Modal busy={busy} title={mode === 'batch' ? 'Tạo lịch nhiều ngày' : 'Tạo lịch một ngày'} onClose={() => setMode('')}><ScheduleForm admin={admin} batch={mode === 'batch'} onSubmit={async body => {
      setBusy(true)
      try {
        if (mode === 'batch') { await api.batch(body); setMode(''); reload() }
        else { const r = await api.create(body); setMode(''); navigate((admin ? '/admin' : '/doctor') + '/schedules/' + r.summary.id) }
      } finally { setBusy(false) }
    }} /></Modal>}</>
}
export function DoctorScheduleList() {
  const calendar = useCalendar(), state = useSchedules(calendar.range)
  return <main><h1>Lịch làm việc của tôi</h1><CreateScheduleButtons reload={state.reload} /><button onClick={state.reload}>Tải lại</button>
    {state.loading ? <p role="status">Đang tải lịch…</p> : state.error ? <p role="alert">{state.error}</p> : !state.data.length && <p>Chưa có lịch trong khoảng đang xem.</p>}
    <ScheduleCalendar calendar={calendar} schedules={state.loading || state.error ? [] : state.data} />
  </main>
}
export function AdminScheduleList() {
  const s = useAdminSchedules(), q = s.query
  return <main><h1>Quản lý lịch làm việc</h1><CreateScheduleButtons admin reload={s.reload} />
    <div className="schedule-filters"><label>Tên bác sĩ<input value={q.keyword} onChange={e => s.change('keyword', e.target.value)} /></label>
      <CatalogSelect label="Bác sĩ" request={doctorService.adminList} value={q.doctorId || ''} onChange={v => s.change('doctorId', v)} />
      <CatalogSelect label="Chuyên khoa" request={specialtyService.getPublicSpecialties} value={q.specialtyId || ''} onChange={v => s.change('specialtyId', v)} />
      <label>Từ ngày<input type="date" value={q.fromDate} onChange={e => s.change('fromDate', e.target.value)} /></label><label>Đến ngày<input type="date" value={q.toDate} onChange={e => s.change('toDate', e.target.value)} /></label>
      <label>Trạng thái<select value={q.isActive ?? ''} onChange={e => s.change('isActive', e.target.value)}><option value="">Tất cả</option><option value="true">Hoạt động</option><option value="false">Ngừng hoạt động</option></select></label>
      <label>Sắp xếp<select value={q.sortBy} onChange={e => s.change('sortBy', e.target.value)}><option value="WorkDate">Ngày làm việc</option><option value="CreatedAt">Ngày tạo</option><option value="DoctorName">Tên bác sĩ</option></select></label>
      <label>Thứ tự<select value={q.sortDirection} onChange={e => s.change('sortDirection', e.target.value)}><option value="ASC">Tăng dần</option><option value="DESC">Giảm dần</option></select></label>
    </div><button onClick={s.reload}>Tải lại</button>{s.loading ? <p role="status">Đang tải lịch…</p> : s.error ? <p role="alert">{s.error}</p> : !s.result?.items.length ? <p>Không có lịch phù hợp.</p> : <div className="table-scroll"><table><thead><tr><th>Bác sĩ</th><th>Ngày</th><th>Tổng giờ</th><th>Còn trống</th><th>Trạng thái</th><th>Thao tác</th></tr></thead><tbody>{s.result.items.map(r => <tr key={r.id}><td>{r.doctorName}</td><td>{dateLabel(r.workDate)}</td><td>{r.totalSlots}</td><td>{r.availableSlots}</td><td>{r.isActive ? 'Hoạt động' : 'Ngừng hoạt động'}</td><td><Link to={'/admin/schedules/' + r.id}>Chi tiết</Link></td></tr>)}</tbody></table></div>}
    <Pagination result={s.result} disabled={s.loading} onChange={p => s.change('pageNumber', p)} itemLabel="lịch" />
  </main>
}
