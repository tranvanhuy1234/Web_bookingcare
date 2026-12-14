import { Link, useSearchParams } from 'react-router-dom'
import { useSpecialties } from '../../hooks/useSpecialties.js'
import SpecialtyList from '../../components/specialty/SpecialtyList.jsx'
import SpecialtyFilters from '../../components/specialty/SpecialtyFilters.jsx'
import Pagination from '../../components/common/Pagination.jsx'
export default function SpecialtiesPage() {
  const [params] = useSearchParams()
  const state = useSpecialties({ keyword: params.get('keyword') || '' })
  return <main className="specialty-page"><p className="breadcrumb"><Link to="/">Trang chủ</Link> / Chuyên khoa</p><h1>Chuyên khoa khám bệnh</h1>
    <p>Tìm hiểu chuyên khoa phù hợp. Thông tin số bác sĩ không phải lịch hẹn có thể đặt ngay.</p>
    <SpecialtyFilters state={state} />{state.loading ? <p role="status">Đang tải chuyên khoa…</p> : state.error ? <p role="alert">{state.error}</p> : <SpecialtyList specialties={state.result?.items} />}
    <Pagination itemLabel="chuyên khoa" result={state.result} disabled={state.loading} onChange={v => state.change('pageNumber', v)} /></main>
}

