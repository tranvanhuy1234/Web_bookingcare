import { Link, useParams } from 'react-router-dom'
import { useState } from 'react'
import { doctorService } from '../../services/doctorService.js'
import { useProfileDetail } from '../../hooks/useProfileQueries.js'
import ProfileSummary from '../../components/common/ProfileSummary.jsx'
import ProfileStateActions from '../../components/common/ProfileStateActions.jsx'
import DoctorFormModal from '../../components/doctor/DoctorFormModal.jsx'
import ManageDoctorSpecialtiesModal from '../../components/doctor/ManageDoctorSpecialtiesModal.jsx'
export default function AdminDoctorDetailPage() {
  const { id } = useParams(), state = useProfileDetail(doctorService.adminDetail, id), [modal, setModal] = useState(null)
  if (state.loading) return <main><p role="status">Đang tải hồ sơ…</p></main>
  if (state.error) return <main><p role="alert">{state.error.message}</p><Link to="/admin/doctors">Danh sách bác sĩ</Link></main>
  const d = state.data
  return <main><Link to="/admin/doctors">← Danh sách bác sĩ</Link><ProfileSummary profile={d} /><p>DoctorId: {d.id} · UserId: {d.userId}</p>
    <p><Link to={'/admin/users/' + d.userId}>Quản lý thông tin tài khoản</Link></p><dl>{Object.entries({ 'Bằng cấp': d.qualification, 'Kinh nghiệm': d.experienceYears + ' năm', 'Giá khám': Number(d.consultationFee).toLocaleString('vi-VN') + ' đ', 'Ngày tạo': d.createdAt, 'Cập nhật': d.updatedAt, 'Ngày xóa': d.deletedAt }).map(([key, value]) => <div key={key}><dt>{key}</dt><dd>{value ?? '—'}</dd></div>)}</dl>
    <p className="plain-description">{d.biography || 'Chưa có tiểu sử.'}</p><h2>Chuyên khoa</h2><ul>{d.specialties.map(s => <li key={s.id}>{s.name}{s.isActive && s.isPrimary ? ' · Chính' : ''}{!s.isActive ? ' · Đã thu hồi' : ''}</li>)}</ul>
    {!d.isDeleted && <div className="actions"><button onClick={() => setModal('edit')}>Cập nhật chuyên môn</button><button onClick={() => setModal('specialties')}>Quản lý chuyên khoa</button></div>}
    <ProfileStateActions doctor profile={d} onAction={doctorService.state} onSaved={state.reload} />
    {modal === 'edit' && <DoctorFormModal doctor={d} onClose={() => setModal(null)} onSaved={state.reload} />}
    {modal === 'specialties' && <ManageDoctorSpecialtiesModal doctor={d} onClose={() => setModal(null)} onSaved={state.reload} />}</main>
}

