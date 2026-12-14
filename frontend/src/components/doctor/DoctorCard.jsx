import RatingDisplay from '../review/RatingDisplay.jsx'
import { useState } from 'react'
import { Link } from 'react-router-dom'
import { avatarUrl } from '../../services/userService.js'
import Icon from '../ui/Icon.jsx'
export function DoctorAvatar({ doctor }) {
 const url=avatarUrl(doctor.avatarUrl),[failed,setFailed]=useState(null)
 return url&&failed!==url?<img className="avatar large" src={url} loading="lazy" alt={doctor.fullName} onError={()=>setFailed(url)}/>:<span className="avatar large" role="img" aria-label="Ảnh đại diện mặc định">{doctor.fullName?.[0]||<Icon name="user" size={32}/>}</span>
}
export default function DoctorCard({ doctor, specialtyId }){
 const profile='/doctors/'+doctor.doctorId+(specialtyId&&doctor.specialties?.some(s=>String(s.id)===String(specialtyId))?'?'+new URLSearchParams({specialtyId:String(specialtyId)}):'')
 return <article className="doctor-card"><div className="bc-doctor-photo"><DoctorAvatar doctor={doctor}/></div><div className="bc-doctor-card-body"><div className="bc-doctor-specialty">{doctor.primarySpecialty?.name||'Thông tin chuyên khoa đang cập nhật'}</div><h2>{doctor.fullName}</h2><p>{doctor.qualification||'Thông tin bằng cấp đang cập nhật'}</p><p><Icon name="book" size={15}/> {doctor.experienceYears} năm kinh nghiệm</p><p className="fee">{Number(doctor.consultationFee).toLocaleString('vi-VN')} đ</p><RatingDisplay value={doctor.averageRating} total={doctor.totalReviews||0}/><div className="bc-doctor-card-actions"><Link className="bc-button bc-button-outline" to={profile}>Xem bác sĩ</Link><Link className="bc-button" to={profile+'#lich-kham'}><Icon name="calendar" size={16}/>Chọn lịch khám</Link></div></div></article>
}
