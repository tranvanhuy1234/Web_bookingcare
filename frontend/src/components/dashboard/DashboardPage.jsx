import Icon from '../ui/Icon.jsx'
import { SkeletonCards } from '../ui/States.jsx'
import { useState } from 'react'
import { Link } from 'react-router-dom'
import { useAuth } from '../../hooks/useAuth.js'
import { useDashboard } from '../../hooks/useDashboard.js'
import { notificationIdentity } from '../../services/signalRService.js'
import { appointmentLabels, clinicTimestamp } from '../../constants/appointmentStatus.js'
import DashboardChart from './DashboardChart.jsx'
const titles = { admin: 'Tổng quan hệ thống', doctor: 'Tổng quan lịch khám của tôi', patient: 'Tổng quan lịch hẹn của tôi' }
function dateLabel(value) { const [y,m,d] = value.split('-'); return d + '/' + m + '/' + y }
function dayBefore(today, days) { const date = new Date(today + 'T00:00:00Z'); date.setUTCDate(date.getUTCDate() - days + 1); return date.toISOString().slice(0, 10) }
function clinicToday() { const p = new Intl.DateTimeFormat('en-CA', { timeZone: 'Asia/Ho_Chi_Minh', year: 'numeric', month: '2-digit', day: '2-digit' }).formatToParts(new Date()); const get = key => p.find(x => x.type === key).value; return get('year') + '-' + get('month') + '-' + get('day') }
export default function DashboardPage({ role }) {
  const auth = useAuth()
  return <DashboardSession key={role + ':' + notificationIdentity({ user: auth.user, accessToken: auth.accessToken })} role={role} userName={auth.user?.fullName} roles={auth.roles || []} />
}
function DashboardSession({ role, userName, roles }) {
  const c = useDashboard(role), [draft, setDraft] = useState({ fromDate: '', toDate: '', groupBy: 'day' }), [validation, setValidation] = useState('')
  function apply(e) {
    e.preventDefault(); setValidation('')
    if (draft.fromDate && draft.toDate && draft.fromDate > draft.toDate) { setValidation('Ngày bắt đầu phải trước hoặc bằng ngày kết thúc.'); return }
    c.apply({ ...draft })
  }
  function preset(days) { const today = c.data?.today || clinicToday(), next = { fromDate: dayBefore(today, days), toDate: today, groupBy: days > 62 ? 'month' : 'day' }; setDraft(next); setValidation(''); c.apply(next) }
  const data = c.data
  return <main className="dashboard-page"><div className="bc-dashboard-welcome"><div><p className="eyebrow">KHÔNG GIAN LÀM VIỆC BOOKINGCARE</p><h1>{titles[role]}</h1><p>Xin chào, {userName}. {role === 'admin' ? 'Số liệu tổng hợp trên toàn hệ thống.' : 'Số liệu chỉ thuộc hồ sơ của bạn.'}</p></div><span aria-hidden="true"><Icon name="calendar" size={36} /></span></div>
    <form className="dashboard-filters" onSubmit={apply}><label>Từ ngày<input type="date" value={draft.fromDate} onChange={e => setDraft(d => ({ ...d, fromDate: e.target.value }))} /></label>
      <label>Đến hết ngày<input type="date" value={draft.toDate} onChange={e => setDraft(d => ({ ...d, toDate: e.target.value }))} /></label>
      <label>Nhóm xu hướng<select value={draft.groupBy} onChange={e => setDraft(d => ({ ...d, groupBy: e.target.value }))}><option value="day">Theo ngày</option><option value="month">Theo tháng</option></select></label><button type="submit">Áp dụng</button>
      <div className="dashboard-presets">{[7,30,90].map(n => <button type="button" key={n} onClick={() => preset(n)}>{n} ngày</button>)}<button type="button" onClick={c.refresh}>Làm mới</button></div>
    </form>
    <p className="hint">Lọc theo ngày khám, tối đa 366 ngày. Khi để trống, mặc định 30 ngày đến hôm nay theo giờ Việt Nam.</p>
    {validation && <p role="alert">{validation}</p>}
    {c.loading ? <div className="bc-dashboard-skeleton"><SkeletonCards count={6} label="Đang tải thống kê…" /></div> : c.error ? <div role="alert"><p>{c.error}</p><button onClick={c.refresh}>Thử lại</button></div> : data && <>
      <p>Khoảng đang xem: {dateLabel(data.fromDate)} – {dateLabel(data.toDate)} · Cập nhật {clinicTimestamp(data.generatedAtUtc)}</p>
      <div className="dashboard-cards" aria-label="Chỉ số lịch hẹn">{[
        ['Tổng lịch hẹn', data.summary.totalAppointments], ['Chờ xác nhận', data.summary.pending], ['Đã xác nhận', data.summary.confirmed], ['Đã hoàn thành', data.summary.completed],
        ['Đã hủy', data.summary.cancelled], ['Hoàn thành / tổng lịch', data.summary.completionRate + '%'],
      ].map(([label, value]) => <article className="dashboard-metric" key={label}><h2>{label}</h2><strong>{value}</strong></article>)}</div>
      {data.summary.totalAppointments === 0 && <p>Chưa có lịch hẹn trong khoảng đã chọn. Bạn có thể đổi khoảng ngày.</p>}
      {role === 'admin' && data.counts && <section className="dashboard-panel"><h2>Đang hoạt động tại thời điểm xem</h2><p>Các số lượng này không phụ thuộc khoảng ngày đã chọn.</p><div className="dashboard-cards">{[
        ['Tài khoản',data.counts.activeUsers,'users'],['Bác sĩ',data.counts.activeDoctors,'doctors'],['Bệnh nhân',data.counts.activePatients,'patients'],['Chuyên khoa',data.counts.activeSpecialties,'specialties'],
      ].map(([name, count, path]) => <Link className="dashboard-metric" key={path} to={'/admin/' + path}><h3>{name}</h3><strong>{count}</strong></Link>)}</div></section>}
      <div className="dashboard-chart-grid"><DashboardChart title="Lịch hẹn theo trạng thái" rows={data.byStatus} label={r => appointmentLabels[r.status]} />
        <DashboardChart title="Xu hướng theo ngày khám" rows={data.trend} label={r => data.groupBy === 'month' ? r.date.slice(0, 7) : dateLabel(r.date)} />
        <DashboardChart title="10 chuyên khoa có nhiều lịch nhất" rows={data.bySpecialty} label={r => r.specialtyName} /></div>
      <section className="dashboard-panel"><h2>Lịch hẹn sắp tới</h2><p>Hôm nay ({dateLabel(data.today)}): {data.todayAppointments} lịch ở mọi trạng thái. Danh sách dưới đây gồm tối đa 5 lịch chờ/xác nhận chưa bắt đầu, không phụ thuộc bộ lọc ngày.</p>
        {!data.upcoming.length ? <p>Không có lịch hẹn sắp tới.</p> : <div className="table-wrap"><table><thead><tr><th>Mã lịch</th><th>Ngày / giờ</th><th>Chuyên khoa</th><th>Trạng thái</th></tr></thead><tbody>{data.upcoming.map(a => <tr key={a.id}><td><Link to={'/' + role + '/appointments/' + a.id}>{a.appointmentCode}</Link></td><td>{dateLabel(a.workDate)} · {a.startTime.slice(0,5)}–{a.endTime.slice(0,5)}</td><td>{a.specialtyName}</td><td>{appointmentLabels[a.status]}</td></tr>)}</tbody></table></div>}
      </section>
      <p className="hint">Mỗi lịch hẹn là một bản ghi; lịch đã đổi vẫn được tính ở trạng thái “Đã đổi lịch”. Tỷ lệ hoàn thành = số lịch hoàn thành / tổng số lịch trong khoảng. Nếu nhóm theo tháng, chỉ tính các ngày trong khoảng đã chọn. Số liệu phản ánh trạng thái hiện tại.</p>
    </>}
    {roles.length > 1 && <nav className="dashboard-actions" aria-label="Chuyển khu vực">{roles.filter(r => ['Admin','Doctor','Patient'].includes(r)).map(r => <Link key={r} to={'/' + r.toLowerCase()}>{r === 'Admin' ? 'Quản trị viên' : r === 'Doctor' ? 'Bác sĩ' : 'Bệnh nhân'}</Link>)}</nav>}
    <nav className="dashboard-actions" aria-label="Truy cập nhanh"><Link to={'/' + role + '/appointments'}>Quản lý lịch hẹn</Link>{role === 'doctor' && <Link to="/doctor/schedules">Lịch làm việc</Link>}{role === 'patient' && <Link to="/doctors">Đặt lịch khám</Link>}{role === 'admin' && <Link to="/admin/audit-logs">Nhật ký hoạt động</Link>}{role !== 'admin' && <Link to="/chat">Tin nhắn</Link>}<Link to="/notifications">Thông báo</Link><Link to="/account/change-password">Đổi mật khẩu</Link><Link to="/account/sessions">Quản lý phiên</Link></nav>
  </main>
}
