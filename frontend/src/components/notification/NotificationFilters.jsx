import { notificationTypes } from '../../constants/notificationTypes.js'
export default function NotificationFilters({ query: q, change }) {
  return <div className="schedule-filters"><label>Trạng thái đọc<select value={q.isRead ?? ''} onChange={e => change('isRead', e.target.value)}><option value="">Tất cả</option><option value="false">Chưa đọc</option><option value="true">Đã đọc</option></select></label>
      <label>Loại thông báo<select value={q.type ?? ''} onChange={e => change('type', e.target.value)}><option value="">Tất cả</option>{notificationTypes.map((name, i) => <option key={name} value={i}>{name}</option>)}</select></label>
      <label>Từ ngày công bố<input type="date" value={q.fromDate || ''} onChange={e => change('fromDate', e.target.value)} /></label><label>Đến ngày công bố<input type="date" value={q.toDate || ''} onChange={e => change('toDate', e.target.value)} /></label>
    </div>
}
