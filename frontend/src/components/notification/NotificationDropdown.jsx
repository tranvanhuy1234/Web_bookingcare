import { useState } from 'react'
import { Link } from 'react-router-dom'
import NotificationItem from './NotificationItem.jsx'
export default function NotificationDropdown({ context, onClose }) {
  const [unreadOnly, setUnreadOnly] = useState(false), [busy, setBusy] = useState(false), [error, setError] = useState('')
  async function all() { if (busy) return; setBusy(true); setError(''); try { await context.markAllAsRead() } catch (e) { setError(e.message) } finally { setBusy(false) } }
  const rows = context.notifications.filter(n => !unreadOnly || !n.isRead)
  return <section id="notification-dropdown" className="notification-dropdown" aria-label="Thông báo gần đây"><h2>Thông báo</h2><p>{context.unreadCount} chưa đọc · {context.connectionStatus === 'connected' ? 'Trực tuyến' : 'REST vẫn có thể tải lại'}</p>
      <div className="calendar-toolbar"><button disabled={busy} onClick={all}>Đọc tất cả</button><button aria-pressed={!unreadOnly} onClick={() => setUnreadOnly(false)}>Tất cả gần đây</button><button aria-pressed={unreadOnly} onClick={() => setUnreadOnly(true)}>Chưa đọc gần đây</button></div>
      {error && <p role="alert">{error}</p>}{context.isLoading ? <p role="status">Đang tải thông báo…</p> : context.error ? <p role="alert">{context.error}</p> : rows.length ? rows.map(n => <NotificationItem key={n.id} notification={n} onOpened={onClose} />) : <p>Chưa có thông báo trong nhóm gần đây.</p>}
      <Link to="/notifications" onClick={onClose}>Xem tất cả thông báo</Link>
    </section>
}
