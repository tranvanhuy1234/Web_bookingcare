import { Link } from 'react-router-dom'
import ReviewStatusBadge from './ReviewStatusBadge.jsx'
import { clinicTimestamp } from '../../constants/appointmentStatus.js'
export default function ReviewTable({ items }) {
  return <div className="table-scroll"><table><thead><tr><th>Mã</th><th>Bệnh nhân</th><th>Bác sĩ</th><th>Sao</th><th>Trạng thái</th><th>Ngày tạo</th><th>Thao tác</th></tr></thead><tbody>{items.map(({ review: r, patientName }) => <tr key={r.id}><td>{r.id}</td><td>{patientName}</td><td>{r.doctorName}</td><td>{r.rating}/5</td><td><ReviewStatusBadge status={r.moderationStatus} isDeleted={r.isDeleted} /></td><td>{clinicTimestamp(r.createdAt)}</td><td><Link to={'/admin/reviews/' + r.id}>Xem / kiểm duyệt</Link></td></tr>)}</tbody></table></div>
}
