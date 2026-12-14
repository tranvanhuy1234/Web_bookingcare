import DoctorReviewsSection from '../../components/review/DoctorReviewsSection.jsx'
import DoctorAvailability from '../../components/schedule/DoctorAvailability.jsx'
import { useEffect } from 'react'
import { Link, useParams, useLocation } from 'react-router-dom'
import { doctorService } from '../../services/doctorService.js'
import { useProfileDetail } from '../../hooks/useProfileQueries.js'
import { DoctorAvatar } from '../../components/doctor/DoctorCard.jsx'
export default function DoctorDetailPage() {
  const { id } = useParams(), state = useProfileDetail(doctorService.detail, id), { hash } = useLocation()
  useEffect(() => { if (state.data && hash === '#lich-kham') { const frame = requestAnimationFrame(() => document.getElementById('lich-kham')?.scrollIntoView({ block: 'start' })); return () => cancelAnimationFrame(frame) } }, [state.data, hash])
  if (state.loading) return <main><p role="status">Đang tải bác sĩ…</p></main>
  if (state.error) return <main><h1>{state.error.status === 404 ? 'Không tìm thấy bác sĩ' : 'Không thể tải hồ sơ'}</h1><p role="alert">{state.error.message}</p><Link to="/doctors">Danh sách bác sĩ</Link></main>
  const d = state.data
  return <main className="bc-doctor-page"><div className="bc-doctor-detail"><section className="bc-doctor-profile"><p className="breadcrumb"><Link to="/doctors">Bác sĩ</Link> / {d.fullName}</p><DoctorAvatar doctor={d} /><h1>{d.fullName}</h1>
    <p>{d.qualification || 'Bằng cấp đang cập nhật'} · {d.experienceYears} năm kinh nghiệm</p><p className="fee">Giá khám: {Number(d.consultationFee).toLocaleString('vi-VN')} đ</p>
    <h2>Chuyên khoa</h2><div className="profile-links">{d.specialties.map(s => <Link key={s.id} to={'/specialties/' + s.slug}>{s.name}{s.isPrimary ? ' · Chính' : ''}</Link>)}</div>
    <h2>Tiểu sử</h2><p className="plain-description">{d.biography || 'Thông tin đang cập nhật.'}</p></section><section id="lich-kham"><DoctorAvailability key={d.doctorId} doctorId={d.doctorId} doctor={d} specialties={d.specialties} /></section></div><DoctorReviewsSection key={d.doctorId} doctorId={d.doctorId} /></main>
}

