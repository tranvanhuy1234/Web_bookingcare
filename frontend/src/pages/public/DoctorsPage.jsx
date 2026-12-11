import { doctorService } from '../../services/doctorService.js'
import { useProfileList } from '../../hooks/useProfileQueries.js'
import DoctorFilters from '../../components/doctor/DoctorFilters.jsx'
import DoctorList from '../../components/doctor/DoctorList.jsx'
import Pagination from '../../components/common/Pagination.jsx'
export default function DoctorsPage() {
  const state = useProfileList(doctorService.list)
  return <main className="specialty-page"><h1>Đội ngũ bác sĩ</h1><DoctorFilters state={state} />
    {state.loading ? <p role="status">Đang tải bác sĩ…</p> : state.error ? <p role="alert">{state.error}</p> : <DoctorList doctors={state.result?.items} />}
    <Pagination itemLabel="bác sĩ" result={state.result} disabled={state.loading} onChange={v => state.change('pageNumber', v)} /></main>
}

