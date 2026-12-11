import ChatUnreadBadge from '../chat/ChatUnreadBadge.jsx'
import NotificationBell from '../notification/NotificationBell.jsx'
import { Link, useNavigate } from 'react-router-dom'
import { useState } from 'react'
import { useAuth } from '../../hooks/useAuth.js'
import { roleHome } from '../../constants/roles.js'
import { avatarUrl } from '../../services/userService.js'
export default function Header() {
  const auth = useAuth()
  const navigate = useNavigate()
  const [error, setError] = useState('')
  async function logout() {
    try { await auth.logout(); navigate('/login') } catch { setError('Chưa thể xác nhận đăng xuất trên máy chủ. Vui lòng thử lại.'); navigate('/login') }
  }
  return <><header><Link className="brand" to="/"><span className="brand-mark">+</span> BookingCare</Link><nav aria-label="Điều hướng chính"><Link to="/specialties">Chuyên khoa</Link><Link to="/doctors">Bác sĩ</Link>{auth.isAuthenticated ? <><ChatUnreadBadge /><NotificationBell /><Link to={roleHome(auth.roles)}>Tài khoản</Link><Link to="/account/profile">{avatarUrl(auth.user?.avatarUrl) && <img className="avatar" src={avatarUrl(auth.user.avatarUrl)} alt="" />}{auth.user?.fullName || 'Hồ sơ'}</Link><Link to="/account/sessions">Phiên đăng nhập</Link><button className="text-button" onClick={logout}>Đăng xuất</button></> : <><Link to="/login">Đăng nhập</Link><Link className="nav-button" to="/register">Đăng ký</Link></>}</nav></header>{error && <p role="alert" className="alert error">{error}</p>}</>
}
