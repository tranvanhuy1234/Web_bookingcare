export default function UserFilters({ query, change, roles }) {
  return <div className="filters">
    <label>Tìm kiếm<input placeholder="Tên, Email, số điện thoại" value={query.keyword} onChange={e => change('keyword', e.target.value)} /></label>
    <label>Vai trò<select value={query.roleId || ''} onChange={e => change('roleId', e.target.value)}><option value="">Tất cả</option>{roles.map(r => <option key={r.id} value={r.id}>{r.name}</option>)}</select></label>
    {[['isActive', 'Hoạt động'], ['isLocked', 'Tạm khóa']].map(([field, label]) => <label key={field}>{label}<select value={query[field] ?? ''} onChange={e => change(field, e.target.value)}><option value="">Tất cả</option><option value="true">Có</option><option value="false">Không</option></select></label>)}
    <label>Tài khoản<select value={String(query.isDeleted)} onChange={e => change('isDeleted', e.target.value === 'true')}><option value="false">Chưa xóa</option><option value="true">Đã xóa mềm</option></select></label>
    <label>Từ ngày<input type="date" value={query.fromDate?.slice(0,10) || ''} onChange={e => change('fromDate', e.target.value ? e.target.value + 'T00:00:00Z' : '')} /></label>
    <label>Đến ngày<input type="date" value={query.toDate?.slice(0,10) || ''} onChange={e => change('toDate', e.target.value ? e.target.value + 'T23:59:59.999Z' : '')} /></label>
    <label>Sắp xếp<select value={query.sortBy} onChange={e => change('sortBy', e.target.value)}>{['Id', 'FullName', 'Email', 'CreatedAt', 'LastLoginAt'].map(x => <option key={x}>{x}</option>)}</select></label>
    <label>Thứ tự<select value={query.sortDirection} onChange={e => change('sortDirection', e.target.value)}><option value="DESC">Giảm dần</option><option value="ASC">Tăng dần</option></select></label>
    <label>Số dòng<select value={query.pageSize} onChange={e => change('pageSize', Number(e.target.value))}>{[10,25,50,100].map(x => <option key={x}>{x}</option>)}</select></label>
  </div>
}

