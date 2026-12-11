import { Link } from 'react-router-dom'
import { useState } from 'react'
import { useAdminSpecialties } from '../../hooks/useSpecialties.js'
import SpecialtyFilters from '../../components/specialty/SpecialtyFilters.jsx'
import SpecialtyStatusBadge from '../../components/specialty/SpecialtyStatusBadge.jsx'
import SpecialtyFormModal from '../../components/specialty/SpecialtyFormModal.jsx'
import SpecialtyActions from '../../components/specialty/SpecialtyActions.jsx'
import { SpecialtyImage } from '../../components/specialty/SpecialtyCard.jsx'
import { specialtyService } from '../../services/specialtyService.js'
import Pagination from '../../components/common/Pagination.jsx'
export default function ManageSpecialtiesPage() {
  const state = useAdminSpecialties()
  const [create, setCreate] = useState(false), [edit, setEdit] = useState(null), [detailError, setDetailError] = useState('')
  async function openEdit(s) {
    setDetailError('')
    try { setEdit(await specialtyService.getById(s.id)) } catch (e) { setDetailError(e.message) }
  }
  return <main><div className="section-heading"><h1>Quản lý chuyên khoa</h1><button onClick={() => setCreate(true)}>Thêm chuyên khoa</button></div>
    <SpecialtyFilters state={state} admin />{detailError && <p role="alert">{detailError}</p>}
    {state.loading ? <p role="status">Đang tải chuyên khoa…</p> : state.error ? <p role="alert">{state.error}</p> : !state.result?.items.length ? <p>Chưa có chuyên khoa phù hợp.</p> :
      <div className="table-scroll"><table><thead><tr><th>Chuyên khoa</th><th>Slug</th><th>Bác sĩ liên kết / hoạt động</th><th>Trạng thái</th><th>Ngày tạo</th><th>Thao tác</th></tr></thead><tbody>
        {state.result.items.map(s => <tr key={s.id}><td><SpecialtyImage specialty={s} className="table-image" /><Link to={'/admin/specialties/' + s.id}>{s.name}</Link></td><td>{s.slug}</td><td>{s.doctorCount} / {s.activeDoctorCount}</td><td><SpecialtyStatusBadge specialty={s} /></td><td>{s.createdAt}</td><td className="actions">
          <Link to={'/admin/specialties/' + s.id}>Chi tiết và hình ảnh</Link>{!s.isDeleted && <button onClick={() => openEdit(s)}>Sửa thông tin</button>}
          <SpecialtyActions specialty={s} onSaved={state.reload} allowEdit={false} /></td></tr>)}
      </tbody></table></div>}
    <Pagination itemLabel="chuyên khoa" result={state.result} disabled={state.loading} onChange={v => state.change('pageNumber', v)} />
    {create && <SpecialtyFormModal onClose={() => setCreate(false)} onSaved={state.reload} />}
    {edit && <SpecialtyFormModal specialty={edit} onClose={() => setEdit(null)} onSaved={state.reload} />}
  </main>
}

