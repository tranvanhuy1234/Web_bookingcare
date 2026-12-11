import { useEffect, useRef, useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { useProfileDetail } from '../../hooks/useProfileQueries.js'
import { conversationService } from '../../services/conversationService.js'
export default function AppointmentChatButton({ appointmentId }) {
  const s = useProfileDetail(conversationService.eligibility, appointmentId), [busy, setBusy] = useState(false), [error, setError] = useState(''), aliveRef = useRef(false), lockRef = useRef(false), navigate = useNavigate()
  useEffect(() => { aliveRef.current = true; return () => { aliveRef.current = false } }, [])
  async function open() {
    if (lockRef.current) return; lockRef.current = true; setBusy(true); setError('')
    try { const d = await conversationService.create(Number(appointmentId)); if (aliveRef.current) navigate('/chat/' + d.conversation.id) }
    catch (e) { if (aliveRef.current) { setError(e.message); s.reload() } } finally { lockRef.current = false; if (aliveRef.current) setBusy(false) }
  }
  if (s.loading) return <p role="status">Đang kiểm tra Chat…</p>
  if (s.error) return <p role="alert">Không thể tải điều kiện Chat. {s.error.message}</p>
  return <section>{(s.data.existingConversationId || s.data.canCreate) && <button disabled={busy} onClick={open}>{busy ? 'Đang mở…' : s.data.existingConversationId ? s.data.isReadOnly ? 'Xem cuộc trò chuyện' : 'Mở cuộc trò chuyện' : 'Nhắn tin'}</button>}{error && <p role="alert">{error}</p>}</section>
}
