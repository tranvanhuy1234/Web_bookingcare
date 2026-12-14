import Icon from '../ui/Icon.jsx'
import { useEffect, useRef, useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { useAuth } from '../../hooks/useAuth.js'
import { useNotifications } from '../../hooks/useNotifications.js'
import { notificationRoute } from '../../utils/notificationRouteUtils.js'
import { notificationTypes } from '../../constants/notificationTypes.js'
import { clinicTimestamp } from '../../constants/appointmentStatus.js'
export default function NotificationItem({ notification: n, onOpened }) {
  const auth = useAuth(), context = useNotifications(), navigate = useNavigate()
  const [busy, setBusy] = useState(false), [error, setError] = useState(''), lock = useRef(false)
  const mounted = useRef(false)
  useEffect(() => { mounted.current = true; return () => { mounted.current = false } }, [])
  async function open() {
    if (lock.current) return
    lock.current = true; setBusy(true); setError('')
    try {
      if (!n.isRead) await context.markAsRead(n.id)
      if (!mounted.current) return
      const route = notificationRoute(n, auth.roles)
      if (route) { onOpened?.(); navigate(route) }
      else setError('Thông báo đã được đọc. Tài nguyên không có đường dẫn phù hợp với quyền hiện tại.')
    } catch (e) { if (mounted.current) setError(e.message) }
    finally { lock.current = false; if (mounted.current) setBusy(false) }
  }
  return <article className={'notification-item ' + (n.isRead ? 'read' : 'unread')}><p className="notification-read-label">{n.isRead ? 'Đã đọc' : 'Chưa đọc'}</p>
    <button className="notification-open" disabled={busy} onClick={open}><span className="notification-type" aria-label={notificationTypes[n.type] || 'Thông báo'}><Icon name={['calendar','check','close','info','clock','refresh','check','chat','star','info'][n.type] || 'bell'} size={18} /></span><strong>{n.title}</strong><span>{n.content}</span></button>
    <small>{clinicTimestamp(n.publishedAt)}</small>{error && <p role="alert">{error}</p>}
  </article>
}
