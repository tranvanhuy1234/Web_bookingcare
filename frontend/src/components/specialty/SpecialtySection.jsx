import { Link } from 'react-router-dom'
import { useSpecialties } from '../../hooks/useSpecialties.js'
import SpecialtyList from './SpecialtyList.jsx'
export default function SpecialtySection() {
  const state = useSpecialties({ pageSize: 8 })
  return <section className="specialty-section"><div className="section-heading"><div><p className="eyebrow">TÌM HIỂU DỊCH VỤ</p><h2>Chuyên khoa khám bệnh</h2></div><Link to="/specialties">Xem tất cả chuyên khoa →</Link></div>
    <p>Tìm hiểu chuyên khoa và đội ngũ bác sĩ. Số lượng bác sĩ không thể hiện lịch khám còn trống.</p>
    {state.loading ? <p role="status">Đang tải chuyên khoa…</p> : state.error ? <p role="alert">{state.error}</p> : <SpecialtyList specialties={state.result?.items} />}</section>
}

