export default function AuditLogStatus({ success }) { return <span className={'audit-status ' + (success ? 'success' : 'failure')}>{success ? 'Thành công' : 'Thất bại'}</span> }
