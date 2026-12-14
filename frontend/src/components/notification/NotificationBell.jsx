import Icon from '../ui/Icon.jsx'
import { useContext, useEffect, useRef, useState } from 'react'
import { NotificationContext } from '../../context/notificationContextValue.js'
import NotificationDropdown from './NotificationDropdown.jsx'
export default function NotificationBell() {
  const context = useContext(NotificationContext), [open, setOpen] = useState(false)
  const root = useRef(null), button = useRef(null)
  useEffect(() => {
    if (!open) return
    const outside = e => { if (!root.current?.contains(e.target)) setOpen(false) }
    const key = e => { if (e.key === 'Escape') { setOpen(false); button.current?.focus() } }
    document.addEventListener('pointerdown', outside); document.addEventListener('keydown', key)
    return () => { document.removeEventListener('pointerdown', outside); document.removeEventListener('keydown', key) }
  }, [open])
  if (!context?.active) return null
  return <div className="notification-bell" ref={root}>
    <button ref={button} aria-label={'Thông báo, ' + context.unreadCount + ' chưa đọc'} aria-expanded={open} aria-controls="notification-dropdown" onClick={() => { setOpen(v => !v); if (!open) context.reload() }}><Icon name="bell" size={20} /> <span>Thông báo</span>{context.unreadCount > 0 && <b className="notification-badge">{context.unreadCount > 99 ? '99+' : context.unreadCount}</b>}</button>
    {open && <NotificationDropdown context={context} onClose={() => setOpen(false)} /> }
  </div>
}
