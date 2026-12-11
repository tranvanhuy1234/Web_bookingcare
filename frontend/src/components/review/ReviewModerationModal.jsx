import { useRef, useState } from 'react'
import Modal from '../common/Modal.jsx'
import RatingDisplay from './RatingDisplay.jsx'
import ReviewReply from './ReviewReply.jsx'
import { reviewService } from '../../services/reviewService.js'
const labels = { approve: 'Phê duyệt đánh giá', reject: 'Từ chối đánh giá', hide: 'Ẩn đánh giá', publish: 'Công bố lại đánh giá' }
export default function ReviewModerationModal({ review, action, onClose, onSaved, onConflict }) {
  const [reason, setReason] = useState(''), [busy, setBusy] = useState(false), [error, setError] = useState(''), lock = useRef(false)
  const needsReason = ['reject', 'hide'].includes(action)
  async function submit(e) {
    e.preventDefault(); if (lock.current) return
    if (needsReason && (!reason.trim() || reason.length > 500)) { setError('Vui lòng nhập lý do, tối đa 500 ký tự.'); return }
    lock.current = true; setBusy(true); setError('')
    try { onSaved(await reviewService.admin.moderate(review.id, action, { expectedVersion: review.expectedVersion, ...(needsReason ? { reason: reason.trim() } : {}) })) }
    catch (e) { setError(e.message); if (e.status === 409) onConflict(e) }
    finally { lock.current = false; setBusy(false) }
  }
  return <Modal title={labels[action]} busy={busy} onClose={onClose}><RatingDisplay value={review.rating} /><p className="plain-description">{review.comment || 'Không có nhận xét.'}</p><ReviewReply reply={review.doctorReply} repliedAt={review.repliedAt} />
    <p>{['approve', 'publish'].includes(action) ? 'Nội dung hiện tại sẽ xuất hiện công khai và được tính vào điểm bác sĩ.' : 'Đánh giá sẽ không được hiển thị công khai hoặc tính vào điểm bác sĩ.'}</p>
    <p>Hãy kiểm tra đúng nội dung đang xem. Không từ chối đánh giá chỉ vì điểm thấp.</p><small>Phiên bản: {review.expectedVersion?.slice(0, 12)}…</small>
    <form onSubmit={submit}>{needsReason && <label>Lý do kiểm duyệt<textarea value={reason} maxLength={500} disabled={busy} onChange={e => setReason(e.target.value)} /><small>{reason.length}/500 ký tự</small></label>}
      {error && <p role="alert">{error}</p>}<button disabled={busy}>{busy ? 'Đang lưu…' : 'Xác nhận quyết định'}</button>
    </form>
  </Modal>
}
