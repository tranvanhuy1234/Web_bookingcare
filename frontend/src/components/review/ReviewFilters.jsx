import { reviewStatusLabels } from '../../constants/reviewStatus.js'
export default function ReviewFilters({ state, role }) {
  const q = state.query, change = state.change
  return <div className="schedule-filters">
    {role === 'admin' && <><label>Tìm bệnh nhân, bác sĩ hoặc mã lịch<input value={q.keyword || ''} maxLength={200} onChange={e => change('keyword', e.target.value)} /></label>
      <label>Mã bác sĩ<input type="number" min="1" value={q.doctorId || ''} onChange={e => change('doctorId', e.target.value)} /></label><label>Mã bệnh nhân<input type="number" min="1" value={q.patientId || ''} onChange={e => change('patientId', e.target.value)} /></label>
      <label>Đánh giá đã xóa<select value={String(q.isDeleted || false)} onChange={e => change('isDeleted', e.target.value)}><option value="false">Chưa xóa</option><option value="true">Đã xóa</option></select></label></>}
    {['patient', 'admin'].includes(role) && <label>Trạng thái kiểm duyệt<select value={q.moderationStatus ?? ''} onChange={e => change('moderationStatus', e.target.value)}><option value="">Tất cả</option>{reviewStatusLabels.map((label, value) => <option key={value} value={value}>{label}</option>)}</select></label>}
    <label>Lọc số sao<select value={q.rating ?? ''} onChange={e => change('rating', e.target.value)}><option value="">Tất cả số sao</option>{[5, 4, 3, 2, 1].map(n => <option key={n} value={n}>{n} sao</option>)}</select></label>
    {role === 'doctor' && <label>Trạng thái phản hồi<select value={q.hasReply ?? ''} onChange={e => change('hasReply', e.target.value)}><option value="">Tất cả</option><option value="true">Đã phản hồi</option><option value="false">Chưa phản hồi</option></select></label>}
    {role !== 'public' && <><label>Từ ngày tạo<input type="date" value={q.fromDate || ''} onChange={e => change('fromDate', e.target.value)} /></label><label>Đến ngày tạo<input type="date" value={q.toDate || ''} onChange={e => change('toDate', e.target.value)} /></label></>}
    <label>Sắp xếp đánh giá<select value={q.sortBy} onChange={e => change('sortBy', e.target.value)}><option value="CreatedAt">Ngày tạo</option><option value="Rating">Số sao</option>{role !== 'public' && <><option value="UpdatedAt">Cập nhật gần nhất</option><option value="ModeratedAt">Quyết định kiểm duyệt</option></>}</select></label>
    <label>Thứ tự đánh giá<select value={q.sortDirection} onChange={e => change('sortDirection', e.target.value)}><option value="DESC">Giảm dần / mới nhất</option><option value="ASC">Tăng dần / cũ nhất</option></select></label>
  </div>
}
