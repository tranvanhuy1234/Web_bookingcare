import Button from '../common/Button.jsx'
export default function SessionCard({ session, busy, onRevoke }) {
  return <article className="session-card"><div><strong>{session.isCurrent ? 'Phiên hiện tại' : 'Phiên đăng nhập'}</strong><p className="device">{session.deviceInfo || 'Thiết bị không xác định'}</p><small>Tạo: {new Date(session.createdAt).toLocaleString('vi-VN')} · Hết hạn: {new Date(session.expiresAt).toLocaleString('vi-VN')}</small></div><Button className="secondary" loading={busy} onClick={() => onRevoke(session)}>Thu hồi phiên</Button></article>
}
