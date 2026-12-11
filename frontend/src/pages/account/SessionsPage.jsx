import { useEffect, useState } from 'react'
import { useAuth } from '../../hooks/useAuth.js'
import { authService } from '../../services/authService.js'
import SessionCard from '../../components/auth/SessionCard.jsx'
import Button from '../../components/common/Button.jsx'
import ErrorMessage from '../../components/common/ErrorMessage.jsx'
export default function SessionsPage() {
  const auth = useAuth()
  const [sessions, setSessions] = useState([]), [error, setError] = useState(''), [busy, setBusy] = useState(false)
  useEffect(() => {
    const controller = new AbortController()
    authService.getSessions(controller.signal).then(setSessions).catch(failure => { if (failure.name !== 'AbortError') setError(failure.message) })
    return () => controller.abort()
  }, [auth.user?.id])
  async function revoke(session) {
    setBusy(true); setError('')
    try { await authService.revokeSession(session); setSessions(old => old.filter(item => item.sessionId !== session.sessionId)) }
    catch (failure) { setError(failure.message) } finally { setBusy(false) }
  }
  async function all() {
    if (!window.confirm('Đăng xuất tất cả thiết bị? Bạn sẽ cần đăng nhập lại.')) return
    setBusy(true)
    try { await auth.logoutAll() } catch (failure) { setError(failure.message) } finally { setBusy(false) }
  }
  return <main className="wide-card"><p className="eyebrow">BẢO MẬT TÀI KHOẢN</p><h1>Phiên đăng nhập</h1><p>Thông tin thiết bị chỉ để tham khảo, không phải bằng chứng nhận dạng.</p>
    <ErrorMessage>{error}</ErrorMessage><div className="session-list">{sessions.map(session => <SessionCard key={session.sessionId} session={session} busy={busy} onRevoke={revoke} />)}</div>
    <Button className="secondary danger" loading={busy} onClick={all}>Đăng xuất tất cả thiết bị</Button></main>
}
