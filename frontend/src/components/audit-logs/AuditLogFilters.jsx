import { auditActions, auditEntities } from '../../constants/auditActions.js'
export default function AuditLogFilters({ filters: f, setFilter, resetFilters, refresh }) {
  const input = (key, label, type = 'text', extra = {}) => <label>{label}<input type={type} value={f[key]} onChange={e => setFilter(key, e.target.value)} maxLength={100} {...extra} /></label>
  return <section className="audit-filters" aria-label="Bộ lọc nhật ký">
    {input('keyword', 'Tìm người thực hiện hoặc hoạt động')}{input('userId', 'Mã người thực hiện', 'number', { min: 1, max: 2147483647 })}
    {input('action', 'Hành động', 'text', { list: 'audit-actions' })}<datalist id="audit-actions">{auditActions.map(a => <option key={a} value={a} />)}</datalist>
    <label>Đối tượng<select value={f.entityName} onChange={e => setFilter('entityName', e.target.value)}><option value="">Tất cả</option>{auditEntities.map(n => <option key={n}>{n}</option>)}</select></label>
    {input('entityId', 'Định danh đối tượng')}{input('fromDate', 'Từ ngày', 'date')}{input('toDate', 'Đến hết ngày', 'date')}
    <label>Kết quả<select value={f.isSuccess} onChange={e => setFilter('isSuccess', e.target.value)}><option value="">Tất cả</option><option value="true">Thành công</option><option value="false">Thất bại</option></select></label>
    {input('correlationId', 'CorrelationId')}
    <label>Thời gian<select value={f.sortDirection} onChange={e => setFilter('sortDirection', e.target.value)}><option value="desc">Mới nhất trước</option><option value="asc">Cũ nhất trước</option></select></label>
    <label>Số dòng<select value={f.pageSize} onChange={e => setFilter('pageSize', Number(e.target.value))}>{[20,50,100].map(n => <option key={n} value={n}>{n}</option>)}</select></label>
    <div><button onClick={resetFilters}>Xóa bộ lọc</button><button onClick={refresh}>Làm mới danh sách</button></div>
    <small>Ngày lọc tính theo giờ Việt Nam, bao gồm toàn bộ ngày kết thúc.</small>
  </section>
}
