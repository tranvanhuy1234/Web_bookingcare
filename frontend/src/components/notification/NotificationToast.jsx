import { useEffect } from 'react'
export default function NotificationToast({ notification, dismiss }) {
  useEffect(() => { const timer = setTimeout(() => dismiss(notification.id), 5000); return () => clearTimeout(timer) }, [notification.id, dismiss])
  return <section role="status" className="notification-toast"><strong>{notification.title}</strong><p>{notification.content}</p><button aria-label="Đóng thông báo nổi" onClick={() => dismiss(notification.id)}>Đóng</button></section>
}
