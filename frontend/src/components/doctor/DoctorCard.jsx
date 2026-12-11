import RatingDisplay from '../review/RatingDisplay.jsx'
import { useState } from 'react'
import { Link } from 'react-router-dom'
import { avatarUrl } from '../../services/userService.js'
export function DoctorAvatar({ doctor }) {
  const url = avatarUrl(doctor.avatarUrl)
  const [failed, setFailed] = useState(null)
  return url && failed !== url ? <img className="avatar large" src={url} alt={doctor.fullName} onError={() => setFailed(url)} /> : <span className="avatar large" aria-label="Ảnh đại diện mặc định">{doctor.fullName?.[0]}</span>
}
export default function DoctorCard({ doctor }) {
  return <article className="doctor-card"><DoctorAvatar doctor={doctor} /><h2>{doctor.fullName}</h2><p>{doctor.qualification || 'Thông tin bằng cấp đang cập nhật'}</p>
    <p>{doctor.primarySpecialty?.name} · {doctor.experienceYears} năm kinh nghiệm</p><p className="fee">{Number(doctor.consultationFee).toLocaleString('vi-VN')} đ</p>
    <RatingDisplay value={doctor.averageRating} total={doctor.totalReviews || 0} /><Link to={'/doctors/' + doctor.doctorId}>Xem bác sĩ →</Link></article>
}

