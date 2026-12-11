import AuditLogStatus from './AuditLogStatus.jsx'
import { auditTimestamp } from '../../utils/auditLogUtils.js'
export default function AuditLogTable({ items, onDetail }) {
  return <div className="table-wrap audit-table"><table><thead><tr>{['Thời gian','Người thực hiện','Hành động','Đối tượng','Định danh','Kết quả','Thao tác'].map(n => <th key={n}>{n}</th>)}</tr></thead><tbody>{items.map(a => <tr key={a.id}>
    <td>{auditTimestamp(a.createdAt)}</td><td>{a.actorDisplayName}{a.userId != null && <small> #{a.userId}</small>}</td><td>{a.action}</td><td>{a.entityName || 'Không xác định'}</td><td>{a.entityId || 'Không có'}</td><td><AuditLogStatus success={a.isSuccess} /></td><td><button onClick={() => onDetail(a.id)}>Xem chi tiết</button></td>
  </tr>)}</tbody></table></div>
}
