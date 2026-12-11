import { Link } from 'react-router-dom'
import { DoctorAvatar } from '../doctor/DoctorCard.jsx'
import RatingDisplay from './RatingDisplay.jsx'
import ReviewReply from './ReviewReply.jsx'
import ReviewStatusBadge from './ReviewStatusBadge.jsx'
import { clinicTimestamp } from '../../constants/appointmentStatus.js'
export default function ReviewCard({ review: r, role = 'public' }) {
  return <article className="review-card">{role === 'patient' && <DoctorAvatar doctor={{ fullName: r.doctorName, avatarUrl: r.doctorAvatarUrl }} />}<h3>{['patient', 'admin'].includes(role) ? r.doctorName : r.reviewerDisplayName || 'Bệnh nhân ẩn danh'}</h3>
    <RatingDisplay value={r.rating} /><p className="plain-description">{r.comment || 'Không có nhận xét bằng văn bản.'}</p>
    {role !== 'public' && role !== 'doctor' && <ReviewStatusBadge status={r.moderationStatus} isDeleted={r.isDeleted} />}
    <small>Ngày tạo: {clinicTimestamp(r.createdAt)}</small>{r.isVerifiedReview && <p>Đánh giá từ lịch khám đã hoàn thành</p>}
    <ReviewReply reply={r.doctorReply} repliedAt={r.repliedAt} />
    {role !== 'public' && <Link to={'/' + role + '/reviews/' + r.id}>Xem đánh giá</Link>}
  </article>
}
