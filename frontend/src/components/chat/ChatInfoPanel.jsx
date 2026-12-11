import { Link } from 'react-router-dom'
import { useState } from 'react'
import { useChat } from '../../hooks/useChat.js'
import { appointmentLabels } from '../../constants/appointmentStatus.js'
export default function ChatInfoPanel() {
  const c = useChat(), d = c.detail, row = d.conversation, me = d.members.find(m => m.userId === c.userId)
  const [busy, setBusy] = useState(false), [error, setError] = useState('')
  async function change(action) { if (busy) return; setBusy(true); setError(''); try { await c.preference(action) } catch (e) { setError(e.message) } finally { setBusy(false) } }
  return <aside className="chat-info"><h2>Thông tin cuộc trò chuyện</h2><p>{row.participantName}</p><p>Lịch hẹn {row.appointmentCode}</p><p>{appointmentLabels[d.appointmentStatus]} · {d.workDate}</p>
    <Link to={'/' + me.role.toLowerCase() + '/appointments/' + row.appointmentId}>Xem lịch hẹn</Link>
    <p>Trạng thái kết nối không khẳng định bác sĩ đang sẵn sàng tư vấn.</p>
    <button disabled={busy} onClick={() => change(row.isArchived ? 'unarchive' : 'archive')}>{row.isArchived ? 'Bỏ lưu trữ' : 'Lưu trữ cuộc trò chuyện'}</button>
    <button disabled={busy} onClick={() => change(row.isMuted ? 'unmute' : 'mute')}>{row.isMuted ? 'Bật thông báo tin mới' : 'Tắt thông báo tin mới'}</button>
    <p>Lưu trữ/tắt thông báo không đánh dấu đã đọc. Không gửi thông tin y tế nhạy cảm khi không cần thiết.</p>{error && <p role="alert">{error}</p>}
  </aside>
}
