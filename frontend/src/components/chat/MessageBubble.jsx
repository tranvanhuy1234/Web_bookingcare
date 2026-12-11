import MessageStatus from './MessageStatus.jsx'
import MessageActions from './MessageActions.jsx'
import { useState } from 'react'
import { useChat } from '../../hooks/useChat.js'
import { clinicTimestamp } from '../../constants/appointmentStatus.js'
import { compareMessageId, isMessageId } from '../../utils/messageUtils.js'
import ReplyPreview from './ReplyPreview.jsx'
import ImageMessage from './ImageMessage.jsx'
import FileMessage from './FileMessage.jsx'
import ConfirmDialog from '../common/ConfirmDialog.jsx'
export default function MessageBubble({ message: m, onReply }) {
  const c = useChat(), own = m.senderId === c.userId, [action, setAction] = useState(''), [content, setContent] = useState(m.content || ''), [busy, setBusy] = useState(false), [error, setError] = useState('')
  const read = own && isMessageId(m.id) && c.detail.otherLastReadMessageId && compareMessageId(m.id, c.detail.otherLastReadMessageId) <= 0
  async function change() {
    if (busy) return; setBusy(true); setError('')
    try { if (action === 'delete') await c.deleteMessage(m); else await c.updateMessage(m, content); setAction('') }
    catch (e) { setError(e.message); if (e.status === 409) setAction('') } finally { setBusy(false) }
  }
  const age = c.now - new Date(m.createdAt.endsWith('Z') ? m.createdAt : m.createdAt + 'Z').getTime()
  return <article className={'message-bubble ' + (own ? 'own' : '')} data-message-id={isMessageId(m.id) ? m.id : undefined}>
    <small>{m.senderName}</small>{m.isDeleted ? <p>Tin nhắn đã được thu hồi</p> : <><ReplyPreview reply={m.replyTo} />
      {m.messageType === 0 ? <p className="chat-text">{m.content}</p> : m.attachment ? m.messageType === 1 ? <ImageMessage message={m} /> : <FileMessage message={m} /> : <p>{m.retryPayload?.file?.name || 'Đang xử lý tệp đính kèm'}</p>}
      <small>{clinicTimestamp(m.createdAt)}{m.editedAt ? ' · Đã chỉnh sửa' : ''}</small>
      <MessageStatus status={m.localStatus} own={own} read={read} />
      <MessageActions message={m} canSend={c.detail.canSend} age={age} onRetry={() => c.retryMessage(m)} onReply={() => onReply(m)} onEdit={() => { setContent(m.content); setAction('edit') }} onDelete={() => setAction('delete')} /></>}
    {error && <p role="alert">{error}</p>}
    {!m.isDeleted && action === 'edit' && <form onSubmit={e => { e.preventDefault(); if (content.trim()) change() }}><label>Sửa nội dung<textarea maxLength={4000} value={content} onChange={e => setContent(e.target.value)} disabled={busy} /></label><button disabled={busy || !content.trim()}>Lưu thay đổi</button><button type="button" disabled={busy} onClick={() => setAction('')}>Hủy</button></form>}
    {!m.isDeleted && action === 'delete' && <ConfirmDialog title="Thu hồi tin nhắn" busy={busy} error={error} onClose={() => setAction('')} onConfirm={change}>Tin nhắn sẽ bị ẩn và tệp không còn tải được qua hệ thống. Không thể thu hồi bản sao đã được tải xuống.</ConfirmDialog>}
  </article>
}
