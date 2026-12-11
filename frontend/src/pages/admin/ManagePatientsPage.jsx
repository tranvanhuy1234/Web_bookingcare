import { Link, useNavigate } from 'react-router-dom'
import { useState } from 'react'
import { useAuth } from '../../hooks/useAuth.js'
import { authRuntime } from '../../services/authRuntime.js'
import { patientService } from '../../services/patientService.js'
import { useProfileList } from '../../hooks/useProfileQueries.js'
import PatientFilters from '../../components/patient/PatientFilters.jsx'
import PatientFormModal from '../../components/patient/PatientFormModal.jsx'
import ProfileStateActions from '../../components/common/ProfileStateActions.jsx'
import Pagination from '../../components/common/Pagination.jsx'
export default function ManagePatientsPage() {
  const state = useProfileList(patientService.list), auth = useAuth(), navigate = useNavigate(), [create, setCreate] = useState(false)
  function saved(result) {
    if (result.roleAdded && result.userId === auth.user.id) { authRuntime.clear(); navigate('/login', { state: { notice: 'Vai trò đã thay đổi. Vui lòng đăng nhập lại.' } }); return }
    navigate('/admin/patients/' + result.id)
  }
  return <main><div className="section-heading"><h1>Quản lý bệnh nhân</h1><button onClick={() => setCreate(true)}>Tạo bệnh nhân</button></div><PatientFilters state={state} />
    {state.loading ? <p role="status">Đang tải bệnh nhân…</p> : state.error ? <p role="alert">{state.error}</p> : !state.result?.items.length ? <p>Chưa có bệnh nhân phù hợp.</p> : <div className="table-scroll"><table><thead><tr><th>Bệnh nhân</th><th>Liên hệ</th><th>Ngày sinh / tuổi</th><th>Trạng thái</th><th>Hồ sơ hoàn thiện</th><th>Thao tác</th></tr></thead><tbody>{state.result.items.map(p => <tr key={p.id}><td><Link to={'/admin/patients/' + p.id}>{p.fullName}</Link></td><td>{p.email}<br />{p.phoneNumber}</td><td>{p.dateOfBirth || 'Chưa cung cấp'}<br />{p.age != null ? p.age + ' tuổi' : ''}</td><td>{p.isActive ? 'Hoạt động' : 'Ngừng hoạt động'}</td><td>{p.profileCompletionPercentage}%</td><td><Link to={'/admin/patients/' + p.id}>Chi tiết bệnh nhân</Link><ProfileStateActions profile={p} onAction={patientService.state} onSaved={state.reload} /></td></tr>)}</tbody></table></div>}
    <Pagination itemLabel="bệnh nhân" result={state.result} disabled={state.loading} onChange={v => state.change('pageNumber', v)} />
    {create && <PatientFormModal onClose={() => setCreate(false)} onSaved={saved} />}</main>
}

