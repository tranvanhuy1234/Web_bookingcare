import { Link, useNavigate } from 'react-router-dom'
import { useState } from 'react'
import { useAuth } from '../../hooks/useAuth.js'
import { authRuntime } from '../../services/authRuntime.js'
import { doctorService } from '../../services/doctorService.js'
import { useProfileList } from '../../hooks/useProfileQueries.js'
import DoctorFilters from '../../components/doctor/DoctorFilters.jsx'
import DoctorFormModal from '../../components/doctor/DoctorFormModal.jsx'
import ProfileStateActions from '../../components/common/ProfileStateActions.jsx'
import Pagination from '../../components/common/Pagination.jsx'
export default function ManageDoctorsPage() {
  const state = useProfileList(doctorService.adminList), auth = useAuth(), navigate = useNavigate(), [create, setCreate] = useState(false)
  function saved(result) {
    if (result.roleAdded && result.userId === auth.user.id) { authRuntime.clear(); navigate('/login', { state: { notice: 'Vai trò đã thay đổi. Vui lòng đăng nhập lại.' } }); return }
    navigate('/admin/doctors/' + result.id)
  }
  return <main><div className="section-heading"><h1>Quản lý bác sĩ</h1><button onClick={() => setCreate(true)}>Tạo bác sĩ</button></div><DoctorFilters state={state} admin />
    {state.loading ? <p role="status">Đang tải bác sĩ…</p> : state.error ? <p role="alert">{state.error}</p> : !state.result?.items.length ? <p>Chưa có bác sĩ phù hợp.</p> : <div className="table-scroll"><table><thead><tr><th>Bác sĩ</th><th>Liên hệ</th><th>Chuyên môn</th><th>Giá khám</th><th>Trạng thái</th><th>Thao tác</th></tr></thead><tbody>{state.result.items.map(d => <tr key={d.id}><td><Link to={'/admin/doctors/' + d.id}>{d.fullName}</Link></td><td>{d.email}<br />{d.phoneNumber}</td><td>{d.qualification}<br />{d.experienceYears} năm</td><td>{Number(d.consultationFee).toLocaleString('vi-VN')} đ</td><td>{d.isDeleted ? 'Đã xóa' : d.isActive ? 'Hoạt động' : 'Ngừng hoạt động'}</td><td><Link to={'/admin/doctors/' + d.id}>Chi tiết bác sĩ</Link><ProfileStateActions profile={d} doctor onAction={doctorService.state} onSaved={state.reload} /></td></tr>)}</tbody></table></div>}
    <Pagination itemLabel="bác sĩ" result={state.result} disabled={state.loading} onChange={v => state.change('pageNumber', v)} />
    {create && <DoctorFormModal onClose={() => setCreate(false)} onSaved={saved} />}</main>
}

