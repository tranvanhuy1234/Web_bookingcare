import { useSpecialties } from '../../hooks/useSpecialties.js'
export default function DoctorFilters({ state, admin = false, fixedSpecialty = false }) {
  const catalog = useSpecialties({ pageSize: 100 }), q = state.query
  return <div className="filters"><label>Tìm bác sĩ<input value={q.keyword} onChange={e => state.change('keyword', e.target.value)} placeholder="Họ tên bác sĩ" /></label>
    {!fixedSpecialty && <label>Chuyên khoa<select value={q.specialtyId || ''} onChange={e => state.change('specialtyId', e.target.value)}><option value="">Tất cả</option>{catalog.result?.items.map(s => <option key={s.id} value={s.id}>{s.name}</option>)}</select></label>}
    {[['minFee', 'Giá từ'], ['maxFee', 'Giá đến'], ['minExperience', 'Kinh nghiệm từ'], ['maxExperience', 'Kinh nghiệm đến']].map(([key, label]) => <label key={key}>{label}<input type="number" min="0" value={q[key] ?? ''} onChange={e => state.change(key, e.target.value)} /></label>)}
    {admin && <><label>Trạng thái hồ sơ<select value={q.isActive ?? ''} onChange={e => state.change('isActive', e.target.value)}><option value="">Tất cả</option><option value="true">Hoạt động</option><option value="false">Ngừng hoạt động</option></select></label>
      <label>Hồ sơ đã xóa<select value={String(q.isDeleted ?? false)} onChange={e => state.change('isDeleted', e.target.value)}><option value="false">Chưa xóa</option><option value="true">Đã xóa</option></select></label></>}
    <label>Sắp xếp bác sĩ<select value={q.sortBy} onChange={e => state.change('sortBy', e.target.value)}><option value="Name">Tên</option><option value="Fee">Giá khám</option><option value="Experience">Kinh nghiệm</option><option value="rating">Điểm đánh giá</option><option value="reviewCount">Số lượng đánh giá</option>{admin && <option value="CreatedAt">Ngày tạo</option>}</select></label>
    <label>Thứ tự<select value={q.sortDirection} onChange={e => state.change('sortDirection', e.target.value)}><option value="ASC">Tăng dần</option><option value="DESC">Giảm dần</option></select></label>
  </div>
}

