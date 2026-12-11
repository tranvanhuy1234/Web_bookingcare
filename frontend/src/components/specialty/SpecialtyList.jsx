import SpecialtyCard from './SpecialtyCard.jsx'
export default function SpecialtyList({ specialties }) {
  if (!specialties?.length) return <p>Chưa có chuyên khoa phù hợp.</p>
  return <div className="specialty-grid">{specialties.map(s => <SpecialtyCard key={s.id} specialty={s} />)}</div>
}

