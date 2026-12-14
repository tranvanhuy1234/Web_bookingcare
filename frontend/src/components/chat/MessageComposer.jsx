import Icon from '../ui/Icon.jsx'
import AttachmentPicker from './AttachmentPicker.jsx'
import { useRef, useState } from 'react'
import { useChat } from '../../hooks/useChat.js'
import { attachmentError } from '../../utils/messageUtils.js'
import ReplyPreview from './ReplyPreview.jsx'
export default function MessageComposer({ reply, onCancelReply }) {
  const c = useChat(), [content, setContent] = useState(''), [file, setFile] = useState(null), [error, setError] = useState(''), lockRef = useRef(false), pickerRef = useRef(null)
  async function send(e) {
    e?.preventDefault(); if (lockRef.current || !c.detail.canSend) return
    if (!file && !content.trim()) { setError('Tin nhắn không được rỗng.'); return }
    if (content.length > 4000) { setError('Tin nhắn tối đa 4000 ký tự.'); return }
    if (file && attachmentError(file)) { setError(attachmentError(file)); return }
    lockRef.current = true; setError('')
    const payload = { clientMessageId: crypto.randomUUID(), content: file ? null : content.trim(), file, replyToMessageId: reply?.id || null }
    setContent(''); setFile(null); if (pickerRef.current) pickerRef.current.value = ''; onCancelReply()
    try { await c.sendMessage(payload) } catch (e) { setError(e.message); setContent(payload.content || ''); setFile(payload.file || null) } finally { lockRef.current = false }
  }
  if (!c.detail.canSend) return <p className="chat-read-only">Cuộc trò chuyện này hiện chỉ cho phép xem lịch sử do trạng thái lịch hẹn hoặc tài khoản.</p>
  return <form className="message-composer" onSubmit={send}><ReplyPreview reply={reply} onCancel={onCancelReply} />
    <label>Tin nhắn<textarea value={content} maxLength={4000} disabled={Boolean(file)} onChange={e => { setContent(e.target.value); c.typingInput() }} onKeyDown={e => { if (e.key === 'Enter' && !e.shiftKey && !e.nativeEvent.isComposing && !e.isComposing) { e.preventDefault(); send() } }} placeholder="Nhập tin nhắn; Shift+Enter để xuống dòng" /></label><small>{content.length}/4000 ký tự</small>
    <AttachmentPicker pickerRef={pickerRef} file={file} onError={setError} onChoose={chosen => { setFile(chosen); if (chosen) setContent('') }} />
    <small>Ảnh ≤5 MB, tài liệu ≤10 MB. PDF, macro, liên kết ngoài hoặc thành phần Office phức tạp bị từ chối. Không gửi thông tin sức khỏe nhạy cảm khi không cần thiết.</small>
    {error && <p role="alert">{error}</p>}<button type="submit"><Icon name="arrow" size={18} />Gửi tin nhắn</button>
  </form>
}
