import { Link, useParams } from 'react-router-dom'
import { useSpecialtyDetail } from '../../hooks/useSpecialtyDetail.js'
import SpecialtyActions from '../../components/specialty/SpecialtyActions.jsx'
import SpecialtyStatusBadge from '../../components/specialty/SpecialtyStatusBadge.jsx'
import SpecialtyImageUploader from '../../components/specialty/SpecialtyImageUploader.jsx'
export default function AdminSpecialtyDetailPage() {
  const { id } = useParams(), state = useSpecialtyDetail(id, true)
  if (state.loading) return <main><p role="status">Đang tải chuyên khoa…</p></main>
  if (state.error) return <main><p role="alert">{state.error.message}</p><Link to="/admin/specialties">Danh sách chuyên khoa</Link></main>
  const s = state.data
  return <main><Link to="/admin/specialties">← Danh sách chuyên khoa</Link><h1>{s.name}</h1><SpecialtyStatusBadge specialty={s} /><p>Slug: <code>{s.slug}</code></p>
    <p className="plain-description">{s.description || 'Chưa có mô tả.'}</p>
    <dl>{Object.entries({ Id: s.id, 'Bác sĩ liên kết': s.doctorCount, 'Bác sĩ đang hoạt động': s.activeDoctorCount, 'Hoạt động': s.isActive ? 'Có' : 'Không', 'Đã xóa': s.isDeleted ? 'Có' : 'Không', 'Ngày tạo': s.createdAt, 'Cập nhật': s.updatedAt, 'Ngày xóa': s.deletedAt }).map(([key, value]) => <div key={key}><dt>{key}</dt><dd>{value ?? '—'}</dd></div>)}</dl>
    <SpecialtyActions specialty={s} onSaved={state.reload} />{!s.isDeleted && <SpecialtyImageUploader specialty={s} onSaved={state.reload} />}</main>
}

