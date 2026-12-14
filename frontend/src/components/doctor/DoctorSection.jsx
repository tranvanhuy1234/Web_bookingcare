import { Link } from 'react-router-dom'
import { doctorService } from '../../services/doctorService.js'
import { useProfileList } from '../../hooks/useProfileQueries.js'
import DoctorList from './DoctorList.jsx'
import Pagination from '../common/Pagination.jsx'
export default function DoctorSection({ specialtyId }) {
  const state = useProfileList(doctorService.list, { pageSize: specialtyId ? 10 : 4, ...(specialtyId ? { specialtyId } : {}) })
  return <section className="specialty-section"><div className="section-heading"><h2>{specialtyId ? 'Bác sĩ thuộc chuyên khoa' : 'Đội ngũ bác sĩ'}</h2><Link to="/doctors">Xem tất cả bác sĩ →</Link></div>
    <p>Tìm hiểu hồ sơ bác sĩ và chọn lịch khám phù hợp với bạn.</p>
    {state.loading ? <p role="status">Đang tải bác sĩ…</p> : state.error ? <p role="alert">{state.error}</p> : <DoctorList doctors={state.result?.items} specialtyId={specialtyId} />}
    {specialtyId && <Pagination itemLabel="bác sĩ" result={state.result} disabled={state.loading} onChange={v => state.change('pageNumber', v)} />}</section>
}

