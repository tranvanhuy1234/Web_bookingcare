import { Link } from 'react-router-dom'
import { useAuth } from '../../hooks/useAuth.js'
const labels = { Admin: 'Quản trị viên', Doctor: 'Bác sĩ', Patient: 'Bệnh nhân' }
export default function RoleDashboard({ role }) {
  const auth = useAuth()
  return <main className="wide-card"><p className="eyebrow">KHU VỰC {labels[role].toUpperCase()}</p><h1>Xin chào, {auth.user?.fullName}</h1><p>Bạn đã đăng nhập với vai trò {labels[role].toLowerCase()}. Các chức năng nghiệp vụ sẽ được bổ sung ở giai đoạn tiếp theo.</p>
    <div className="dashboard-actions"><Link className="nav-button" to="/account/change-password">Đổi mật khẩu</Link><Link className="nav-button secondary" to="/account/sessions">Quản lý phiên</Link></div>
    {auth.roles.length > 1 && <div className="role-links"><h3>Chuyển khu vực</h3>{auth.roles.map(name => <Link key={name} to={'/' + name.toLowerCase()}>{labels[name] || name}</Link>)}</div>}</main>
}
