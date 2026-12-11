import { reviewStatuses } from '../../constants/reviewStatus.js'
import { useState } from 'react'
import { Link } from 'react-router-dom'
import { useReviewEligibility } from '../../hooks/useReviewQueries.js'
import CreateReviewModal from './CreateReviewModal.jsx'
export default function AppointmentReviewPanel({ appointment }) {
  const eligibility = useReviewEligibility(appointment.id), [open, setOpen] = useState(false), [notice, setNotice] = useState('')
  if (eligibility.loading) return <p role="status">Đang kiểm tra điều kiện đánh giá…</p>
  if (eligibility.error) return <section><p role="alert">{eligibility.error.message}</p><button onClick={eligibility.reload}>Kiểm tra lại đánh giá</button></section>
  const e = eligibility.data
  return <section><h2>Đánh giá buổi khám</h2>{notice && <p role="status">{notice}</p>}
    {e.canReview || e.canRestore ? <button onClick={() => setOpen(true)}>{e.canRestore ? 'Đánh giá lại' : 'Đánh giá bác sĩ'}</button> : <p>{e.reasonCode === 'REVIEW_HIDDEN' ? 'Đánh giá đang bị ẩn. Vui lòng xem lý do kiểm duyệt.' : 'Bạn đã có đánh giá hoặc chưa đủ điều kiện gửi mới.'}</p>}
    {e.existingReviewId && <Link to={'/patient/reviews/' + e.existingReviewId}>Xem đánh giá của tôi</Link>}
    {open && <CreateReviewModal appointmentId={appointment.id} appointment={appointment} hiddenRestore={e.canRestore && e.reasonCode === 'REVIEW_HIDDEN'} onClose={() => setOpen(false)}
      onConflict={() => { setOpen(false); setNotice('Dữ liệu đã thay đổi. Vui lòng kiểm tra lại.'); eligibility.reload() }}
      onSaved={r => { setOpen(false); setNotice(r.moderationStatus === reviewStatuses.Hidden ? 'Đánh giá vẫn bị ẩn và cần quản trị viên xem xét.' : 'Đã gửi đánh giá, đang chờ kiểm duyệt.'); eligibility.reload() }} />}
  </section>
}
