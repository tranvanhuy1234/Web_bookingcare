import Avatar from '../ui/Avatar.jsx'
import { Link, useParams } from 'react-router-dom'
import { useChat } from '../../hooks/useChat.js'
import Pagination from '../common/Pagination.jsx'
import { clinicTimestamp } from '../../constants/appointmentStatus.js'
export default function ConversationList() {
  const c = useChat(), q = c.query, { conversationId } = useParams()
  return <aside className="chat-conversations"><h1>Tin nhắn</h1><label>Tìm người trò chuyện hoặc mã lịch<input value={q.keyword} maxLength={200} onChange={e => c.changeQuery('keyword', e.target.value)} /></label>
    <label>Danh sách<select value={q.isArchived ? 'archive' : q.hasUnread === true ? 'unread' : 'all'} onChange={e => { c.changeQuery('isArchived', e.target.value === 'archive'); c.changeQuery('hasUnread', e.target.value === 'unread' ? true : '') }}><option value="all">Danh sách chính</option><option value="unread">Chưa đọc</option><option value="archive">Đã lưu trữ</option></select></label>
    <button onClick={c.loadConversations}>Tải lại danh sách</button>
    {c.listLoading ? <p role="status">Đang tải cuộc trò chuyện…</p> : c.listError ? <p role="alert">{c.listError}</p> : !c.conversations?.items.length ? <p>Chưa có cuộc trò chuyện phù hợp. Mở Chat từ lịch hẹn của bạn.</p> : c.conversations.items.map(row => <Link className={'conversation-item ' + (row.id === conversationId ? 'selected' : '')} key={row.id} to={'/chat/' + row.id}>
      <span className="bc-conversation-person"><Avatar name={row.participantName} url={row.participantAvatarUrl} /><strong>{row.participantName}</strong></span><small>{row.participantRole === 'Doctor' ? 'Bác sĩ' : 'Bệnh nhân'} · {row.appointmentCode}</small><span>{row.lastMessagePreview || 'Chưa có tin nhắn'}</span>
      <small>{clinicTimestamp(row.lastMessageAt || row.createdAt)}{row.isMuted ? ' · Đã tắt thông báo' : ''}{row.isReadOnly ? ' · Chỉ đọc' : ''}</small>{row.unreadCount > 0 && <b>{row.unreadCount > 99 ? '99+' : row.unreadCount} chưa đọc</b>}
    </Link>)}
    <Pagination result={c.conversations} disabled={c.listLoading} onChange={p => c.changeQuery('pageNumber', p)} itemLabel="cuộc trò chuyện" />
  </aside>
}
