import { EmptyState } from '../ui/States.jsx'
import DoctorCard from './DoctorCard.jsx'
export default function DoctorList({ doctors, specialtyId }) {
  return doctors?.length ? <div className="specialty-grid">{doctors.map(d => <DoctorCard key={d.doctorId} doctor={d} specialtyId={specialtyId} />)}</div> : <EmptyState title="Chưa có bác sĩ phù hợp.">Hãy thay đổi từ khóa hoặc bộ lọc để tìm thêm lựa chọn.</EmptyState>
}

