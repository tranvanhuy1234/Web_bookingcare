export default function PatientFilters({ state }) {
  const q = state.query
  return <div className="filters"><label>Tìm bệnh nhân<input value={q.keyword} placeholder="Tên, Email, điện thoại" onChange={e => state.change('keyword', e.target.value)} /></label>
    <label>Giới tính<select value={q.gender ?? ''} onChange={e => state.change('gender', e.target.value)}><option value="">Tất cả</option><option value="0">Nam</option><option value="1">Nữ</option><option value="2">Khác</option></select></label>
    {[['minAge', 'Tuổi từ'], ['maxAge', 'Tuổi đến']].map(([key, label]) => <label key={key}>{label}<input type="number" min="0" max="150" value={q[key] ?? ''} onChange={e => state.change(key, e.target.value)} /></label>)}
    <label>Trạng thái hồ sơ<select value={q.isActive ?? ''} onChange={e => state.change('isActive', e.target.value)}><option value="">Tất cả</option><option value="true">Hoạt động</option><option value="false">Ngừng hoạt động</option></select></label>
    <label>Sắp xếp bệnh nhân<select value={q.sortBy} onChange={e => state.change('sortBy', e.target.value)}><option value="Name">Tên</option><option value="DateOfBirth">Ngày sinh</option><option value="CreatedAt">Ngày tạo</option></select></label>
    <label>Thứ tự<select value={q.sortDirection} onChange={e => state.change('sortDirection', e.target.value)}><option value="ASC">Tăng dần</option><option value="DESC">Giảm dần</option></select></label>
  </div>
}

