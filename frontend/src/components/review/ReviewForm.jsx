import { useRef, useState } from 'react'
import StarRating from './StarRating.jsx'
import { privacyWarning } from '../../constants/reviewStatus.js'
export default function ReviewForm({ initial, onSubmit, onBusy, onConflict, submitLabel = 'Gửi đánh giá', doctorName, specialtyName }) {
  const [rating, setRating] = useState(initial?.rating ?? null), [comment, setComment] = useState(initial?.comment || '')
  const [busy, setBusy] = useState(false), [error, setError] = useState(''), lock = useRef(false)
  async function submit(e) {
    e.preventDefault(); if (lock.current) return
    if (!Number.isInteger(rating) || rating < 1 || rating > 5) { setError('Vui lòng chủ động chọn từ 1 đến 5 sao.'); return }
    if (comment.length > 2000) { setError('Nhận xét tối đa 2000 ký tự.'); return }
    lock.current = true; setBusy(true); onBusy?.(true); setError('')
    try { await onSubmit({ rating, comment: comment.trim() || null }) }
    catch (failure) { setError(failure.message); if (failure.status === 409) onConflict?.(failure) }
    finally { lock.current = false; setBusy(false); onBusy?.(false) }
  }
  return <form className="review-form" onSubmit={submit}>{doctorName && <p>Bác sĩ: {doctorName} · {specialtyName}</p>}<p>Đánh giá sẽ được kiểm duyệt trước khi công bố.</p><p className="privacy-warning">{privacyWarning}</p>
    <StarRating value={rating} onChange={setRating} disabled={busy} /><label>Nhận xét (không bắt buộc)<textarea maxLength={2000} value={comment} disabled={busy} onChange={e => setComment(e.target.value)} /></label><small>{comment.length}/2000 ký tự</small>
    {error && <p role="alert">{error}</p>}<button type="submit" disabled={busy}>{busy ? 'Đang gửi…' : submitLabel}</button>
  </form>
}
