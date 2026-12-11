export default function SpecialtyFilters({ state, admin = false }) {
  const q = state.query
  return <div className="filters"><label>Tìm chuyên khoa<input value={q.keyword} placeholder="Tên hoặc Slug chuyên khoa" onChange={e => state.change('keyword', e.target.value)} maxLength={100} /></label>
    {admin && <><label>Trạng thái<select value={q.isActive ?? ''} onChange={e => state.change('isActive', e.target.value)}><option value="">Tất cả</option><option value="true">Hoạt động</option><option value="false">Ngừng hoạt động</option></select></label>
      <label>Bản ghi<select value={String(q.isDeleted)} onChange={e => state.change('isDeleted', e.target.value === 'true')}><option value="false">Chưa xóa</option><option value="true">Đã xóa</option></select></label></>}
    <label>Sắp xếp theo<select value={q.sortBy} onChange={e => state.change('sortBy', e.target.value)}><option value="Name">Tên chuyên khoa</option><option value="DoctorCount">Số bác sĩ</option>{admin && <option value="CreatedAt">Ngày tạo</option>}</select></label>
    <label>Thứ tự<select value={q.sortDirection} onChange={e => state.change('sortDirection', e.target.value)}><option value="ASC">Tăng dần</option><option value="DESC">Giảm dần</option></select></label>
    <label>Số chuyên khoa mỗi trang<select value={q.pageSize} onChange={e => state.change('pageSize', Number(e.target.value))}>{[10,25,50,100].map(n => <option key={n}>{n}</option>)}</select></label>
  </div>
}

