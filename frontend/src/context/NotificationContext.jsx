import { useCallback, useEffect, useRef, useState } from 'react'
import { NotificationContext } from './notificationContextValue.js'
import { useAuth } from '../hooks/useAuth.js'
import { useNotificationConnection } from '../hooks/useNotificationConnection.js'
import { notificationIdentity } from '../services/signalRService.js'
import { notificationService } from '../services/notificationService.js'
import { conversationService } from '../services/conversationService.js'
import { suppressChatToast } from '../services/chatToastPolicy.js'
import NotificationToast from '../components/notification/NotificationToast.jsx'
export function NotificationProvider({ children }) {
  const auth = useAuth()
  const active = auth.isAuthenticated && !auth.isLoading
  const identity = active ? notificationIdentity({ user: auth.user, accessToken: auth.accessToken }) : ''
  return <NotificationSession key={identity || 'guest'} active={active} identity={identity}>{children}</NotificationSession>
}
function NotificationSession({ active, identity, children }) {
  const [state, setState] = useState({ notifications: [], unreadCount: 0, isLoading: active, error: '' })
  const [connectionStatus, setStatus] = useState('disconnected'), [toasts, setToasts] = useState([]), [revision, setRevision] = useState(0)
  const alive = useRef(false), request = useRef(null), generation = useRef(0), debounce = useRef(null), seen = useRef(new Set()), toastRequests = useRef(new Set())
  const dismiss = useCallback(id => setToasts(v => v.filter(n => n.id !== id)), [])
  const refresh = useCallback(async () => {
    if (!active || !alive.current) return
    request.current?.abort()
    const c = new AbortController(), version = ++generation.current
    request.current = c
    setState(s => ({ ...s, isLoading: true, error: '' }))
    try {
      const [result, count] = await Promise.all([notificationService.list({ pageNumber: 1, pageSize: 8 }, c.signal), notificationService.count(c.signal)])
      if (!c.signal.aborted && alive.current && version === generation.current) {
        setState({ notifications: result.items, unreadCount: count.unreadCount, isLoading: false, error: '' })
        setRevision(v => v + 1)
      }
    } catch (e) {
      if (!c.signal.aborted && alive.current && version === generation.current) setState(s => ({ ...s, isLoading: false, error: e.message }))
    }
  }, [active])
  const invalidate = useCallback(() => {
    if (!alive.current || !active) return
    clearTimeout(debounce.current)
    debounce.current = setTimeout(refresh, 150)
  }, [active, refresh])
  const signal = useCallback((name, payload) => {
    invalidate()
    const id = payload?.notificationId
    if (name !== 'NotificationReceived' || typeof id !== 'string' || !/^[1-9]\d{0,18}$/.test(id) || seen.current.has(id) || seen.current.size >= 5000 || !alive.current) return
    seen.current.add(id)
    const c = new AbortController()
    toastRequests.current.add(c)
    notificationService.detail(id, c.signal).then(async n => {
      if (n.referenceType === 'Conversation') {
        if (suppressChatToast(n.referenceId)) return
        try { const detail = await conversationService.detail(n.referenceId, c.signal); if (detail.conversation.isMuted || suppressChatToast(n.referenceId)) return } catch { return }
      }
      if (!c.signal.aborted && alive.current && n.id === id && n.publishedAt) setToasts(v => [...v, n].slice(-3))
    }).catch(() => {}).finally(() => toastRequests.current.delete(c))
  }, [invalidate])
  const connectionState = useCallback(value => { if (alive.current) setStatus(value) }, [])
  useEffect(() => {
    alive.current = true
    const requests = toastRequests.current
    const cancelPending = () => { generation.current++; request.current?.abort(); clearTimeout(debounce.current) }
    if (active) refresh()
    const focus = () => { if (document.visibilityState === 'visible') invalidate() }
    document.addEventListener('visibilitychange', focus)
    return () => {
      alive.current = false; cancelPending()
      requests.forEach(c => c.abort()); requests.clear()
      document.removeEventListener('visibilitychange', focus)
    }
  }, [active, refresh, invalidate])
  useNotificationConnection(active, identity, signal, connectionState, invalidate)
  const markAsRead = useCallback(async id => { await notificationService.read(id); if (alive.current) await refresh() }, [refresh])
  const markAllAsRead = useCallback(async () => { await notificationService.readAll(); if (alive.current) await refresh() }, [refresh])
  return <NotificationContext.Provider value={{ ...state, active, identity, revision, connectionStatus, reload: refresh, refreshNotifications: refresh, refreshUnreadCount: refresh, markAsRead, markAllAsRead }}>
    {children}<aside className="notification-toasts" aria-label="Thông báo mới">{toasts.map(n => <NotificationToast key={n.id} notification={n} dismiss={dismiss} />)}</aside>
  </NotificationContext.Provider>
}
