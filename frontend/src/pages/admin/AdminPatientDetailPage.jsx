import { Link, useParams } from 'react-router-dom'
import { useState } from 'react'
import { patientService } from '../../services/patientService.js'
import { useProfileDetail } from '../../hooks/useProfileQueries.js'
import ProfileSummary from '../../components/common/ProfileSummary.jsx'
import ProfileStateActions from '../../components/common/ProfileStateActions.jsx'
import PatientFormModal from '../../components/patient/PatientFormModal.jsx'
export default function AdminPatientDetailPage() {
  const { id } = useParams(), state = useProfileDetail(patientService.detail, id), [edit, setEdit] = useState(false)
  if (state.loading) return <main><p role="status">Đang tải hồ sơ…</p></main>
  if (state.error) return <main><p role="alert">{state.error.message}</p><Link to="/admin/patients">Danh sách bệnh nhân</Link></main>
  const p = state.data
  return <main><Link to="/admin/patients">← Danh sách bệnh nhân</Link><ProfileSummary profile={p} /><p>PatientId: {p.id} · UserId: {p.userId}</p><Link to={'/admin/users/' + p.userId}>Quản lý thông tin tài khoản</Link>
    <dl>{Object.entries({ 'Ngày sinh': p.dateOfBirth, 'Tuổi': p.age, 'Giới tính': p.gender == null ? null : ['Nam', 'Nữ', 'Khác'][p.gender], 'Địa chỉ': p.address, 'Hoàn thiện hồ sơ': p.profileCompletionPercentage + '%', 'Ngày tạo': p.createdAt, 'Cập nhật': p.updatedAt }).map(([key, value]) => <div key={key}><dt>{key}</dt><dd>{value ?? 'Chưa cung cấp'}</dd></div>)}</dl>
    <button onClick={() => setEdit(true)}>Cập nhật hồ sơ bệnh nhân</button><ProfileStateActions profile={p} onAction={patientService.state} onSaved={state.reload} />
    {edit && <PatientFormModal patient={p} onClose={() => setEdit(false)} onSaved={state.reload} />}</main>
}

