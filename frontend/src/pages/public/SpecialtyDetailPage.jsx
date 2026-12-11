import DoctorSection from '../../components/doctor/DoctorSection.jsx'
import { Link, useParams } from 'react-router-dom'
import { useSpecialtyDetail } from '../../hooks/useSpecialtyDetail.js'
import { SpecialtyImage } from '../../components/specialty/SpecialtyCard.jsx'
export default function SpecialtyDetailPage() {
  const { slug } = useParams(), state = useSpecialtyDetail(slug)
  if (state.loading) return <main><p role="status">Đang tải chuyên khoa…</p></main>
  if (state.error) return <main><h1>{state.error.status === 404 ? 'Không tìm thấy chuyên khoa' : 'Không thể tải chuyên khoa'}</h1><p role="alert">{state.error.message}</p><Link to="/specialties">Danh sách chuyên khoa</Link></main>
  const s = state.data
  return <main className="specialty-page"><p className="breadcrumb"><Link to="/">Trang chủ</Link> / <Link to="/specialties">Chuyên khoa</Link> / {s.name}</p>
    <h1>{s.name}</h1><SpecialtyImage specialty={s} className="detail-image" /><p className="plain-description">{s.description || 'Thông tin mô tả đang được cập nhật.'}</p>
    <p>{s.doctorCount} bác sĩ đang hoạt động trong chuyên khoa. Số lượng này không thể hiện số lịch khám còn trống.</p><DoctorSection key={s.id} specialtyId={s.id} /></main>
}

