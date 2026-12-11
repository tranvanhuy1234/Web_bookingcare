import { clinicTimestamp } from '../../constants/appointmentStatus.js'
export default function ReviewReply({ reply, repliedAt }) { return reply ? <blockquote className="review-reply"><strong>Phản hồi của bác sĩ</strong><p className="plain-description">{reply}</p><small>{clinicTimestamp(repliedAt)}</small></blockquote> : null }
