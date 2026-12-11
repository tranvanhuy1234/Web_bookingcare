import { useState } from 'react'
import { useAuth } from '../../hooks/useAuth.js'
import { notificationIdentity } from '../../services/signalRService.js'
import { useAuditLogs } from '../../hooks/useAuditLogs.js'
import Pagination from '../../components/common/Pagination.jsx'
import AuditLogFilters from '../../components/audit-logs/AuditLogFilters.jsx'
import AuditLogTable from '../../components/audit-logs/AuditLogTable.jsx'
import AuditLogDetailModal from '../../components/audit-logs/AuditLogDetailModal.jsx'
export default function AuditLogPage() {
  const auth = useAuth()
  return <AuditSession key={notificationIdentity({ user: auth.user, accessToken: auth.accessToken })} />
}
function AuditSession() {
  const c = useAuditLogs(), [selected, setSelected] = useState(null)
  return <main className="audit-page"><h1>Nhật ký hoạt động</h1><p>Chỉ đọc các hoạt động đã được chọn ghi nhận. Tên người thực hiện phản ánh dữ liệu hiện tại.</p>
    <AuditLogFilters {...c} />
    {c.loading ? <p role="status">Đang tải nhật ký…</p> : c.error ? <p role="alert">{c.error}</p> : !c.result?.items.length ? <p>Không có nhật ký phù hợp.</p> : <AuditLogTable items={c.result.items} onDetail={setSelected} />}
    <Pagination result={c.result} onChange={p => c.setFilter('pageNumber', p)} disabled={c.loading} itemLabel="nhật ký" />
    {selected && <AuditLogDetailModal key={selected} id={selected} onClose={() => setSelected(null)} onCorrelate={id => { setSelected(null); c.correlate(id) }} />}
  </main>
}
