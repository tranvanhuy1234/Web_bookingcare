import { useState } from 'react'
import Modal from '../common/Modal.jsx'
import ReviewForm from './ReviewForm.jsx'
import { reviewService } from '../../services/reviewService.js'
import { reviewStatuses } from '../../constants/reviewStatus.js'
export default function EditReviewModal({ review, onClose, onSaved, onConflict }) {
  const [busy, setBusy] = useState(false)
  if (review.moderationStatus === reviewStatuses.Hidden) return <Modal title="Đánh giá đang bị ẩn" onClose={onClose}><p>Không thể chỉnh sửa thông thường. Cần quản trị viên xem xét quyết định ẩn.</p></Modal>
  return <Modal title="Chỉnh sửa đánh giá" busy={busy} onClose={onClose}>
    {review.moderationStatus === reviewStatuses.Published && <p>Sau khi thay đổi, đánh giá sẽ chờ kiểm duyệt lại và phản hồi cũ của bác sĩ sẽ bị xóa.</p>}
    {review.moderationReason && <p>Lý do kiểm duyệt: {review.moderationReason}</p>}
    <ReviewForm initial={review} doctorName={review.doctorName} specialtyName={review.specialtyName} onBusy={setBusy} onConflict={onConflict} submitLabel="Lưu và gửi kiểm duyệt"
      onSubmit={async values => onSaved(await reviewService.patient.update(review.id, { ...values, expectedVersion: review.expectedVersion }))} />
  </Modal>
}
