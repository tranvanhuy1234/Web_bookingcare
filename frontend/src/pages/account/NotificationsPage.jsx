import { useState } from 'react'
import { useNotifications } from '../../hooks/useNotifications.js'
import { useNotificationList } from '../../hooks/useNotificationList.js'
import NotificationList from '../../components/notification/NotificationList.jsx'
import NotificationFilters from '../../components/notification/NotificationFilters.jsx'
import Pagination from '../../components/common/Pagination.jsx'
export default function NotificationsPage() {
  const context = useNotifications(), list = useNotificationList(), q = list.query
  const [busy, setBusy] = useState(false), [error, setError] = useState('')
  async function readAll() { if (busy) return; setBusy(true); setError(''); try { await context.markAllAsRead() } catch (e) { setError(e.message) } finally { setBusy(false) } }
  return <main><h1>Trung tâm thông báo</h1><p>{context.unreadCount} thông báo chưa đọc</p><div className="calendar-toolbar"><button disabled={busy} onClick={readAll}>Đánh dấu tất cả đã đọc</button><button onClick={() => { list.reload(); context.reload() }}>Tải lại</button></div>
    <NotificationFilters query={q} change={list.change} />{error && <p role="alert">{error}</p>}{list.loading ? <p role="status">Đang tải thông báo…</p> : list.error ? <p role="alert">{list.error}</p> : !list.result?.items.length ? <p>Chưa có thông báo phù hợp.</p> : <NotificationList items={list.result.items} />}
    <Pagination result={list.result} disabled={list.loading} onChange={p => list.change('pageNumber', p)} itemLabel="thông báo" />
  </main>
}
