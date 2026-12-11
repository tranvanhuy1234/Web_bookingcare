import { useRef, useState } from 'react'
import { privacyWarning } from '../../constants/reviewStatus.js'
export default function ReplyForm({ initial = '', onSubmit, onCancel }) {
  const [reply, setReply] = useState(initial), [busy, setBusy] = useState(false), [error, setError] = useState(''), lock = useRef(false)
  async function submit(e) {
    e.preventDefault(); if (lock.current) return
    if (!reply.trim() || reply.length > 2000) { setError('Phản hồi bắt buộc, tối đa 2000 ký tự.'); return }
    lock.current = true; setBusy(true); setError('')
    try { await onSubmit(reply.trim()) } catch (e) { setError(e.message) } finally { lock.current = false; setBusy(false) }
  }
  return <form className="review-form" onSubmit={submit}><p className="privacy-warning">{privacyWarning} Không công khai nội dung trao đổi riêng tư hoặc dùng ngôn từ xúc phạm.</p>
    <label>Phản hồi của bác sĩ<textarea value={reply} maxLength={2000} disabled={busy} onChange={e => setReply(e.target.value)} /></label><small>{reply.length}/2000 ký tự</small>{error && <p role="alert">{error}</p>}
    <button disabled={busy}>Lưu phản hồi</button><button type="button" disabled={busy} onClick={onCancel}>Hủy</button>
  </form>
}
