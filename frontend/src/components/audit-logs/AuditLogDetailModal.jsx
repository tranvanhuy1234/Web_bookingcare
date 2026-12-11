import Modal from '../common/Modal.jsx'
import AuditLogStatus from './AuditLogStatus.jsx'
import AuditLogDiffViewer from './AuditLogDiffViewer.jsx'
import { useAuditLogDetail } from '../../hooks/useAuditLogDetail.js'
import { auditTimestamp } from '../../utils/auditLogUtils.js'
export default function AuditLogDetailModal({ id, onClose, onCorrelate }) {
  const { detail: d, loading, error } = useAuditLogDetail(id)
  return <Modal title="Chi tiết nhật ký hoạt động" onClose={onClose}>
    {loading ? <p role="status">Đang tải nhật ký…</p> : error ? <p role="alert">{error}</p> : d && <>
      <dl className="audit-metadata">{Object.entries({ 'Mã nhật ký': d.id, 'Người thực hiện (hiện tại)': d.actorDisplayName, 'Mã người thực hiện': d.userId, 'Hành động': d.action, 'Đối tượng': d.entityName, 'Định danh đối tượng': d.entityId, 'Thời gian Việt Nam': auditTimestamp(d.createdAt), 'HTTP Method': d.httpMethod, 'HTTP StatusCode': d.statusCode, 'Đường dẫn': d.requestPath, 'IP': d.ipAddress, 'UserAgent (khai báo)': d.userAgent, CorrelationId: d.correlationId }).map(([key, value]) => <div key={key}><dt>{key}</dt><dd>{value == null ? 'Không xác định' : String(value)}</dd></div>)}</dl>
      <AuditLogStatus success={d.isSuccess} /><p>Kết quả nghiệp vụ và HTTP StatusCode là hai thông tin khác nhau.</p>
      {d.correlationId && <button onClick={() => onCorrelate(d.correlationId)}>Xem hoạt động cùng Request</button>}
      <AuditLogDiffViewer oldValues={d.oldValues} newValues={d.newValues} />
    </>}
  </Modal>
}
