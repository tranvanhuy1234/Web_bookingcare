import { EmptyState } from '../ui/States.jsx'
import SpecialtyCard from './SpecialtyCard.jsx'
export default function SpecialtyList({ specialties }) {
  if (!specialties?.length) return <EmptyState title="Chưa có chuyên khoa phù hợp.">Thử tìm kiếm bằng từ khóa khác.</EmptyState>
  return <div className="specialty-grid">{specialties.map(s => <SpecialtyCard key={s.id} specialty={s} />)}</div>
}

