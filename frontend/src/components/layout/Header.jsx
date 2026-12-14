import { Link, NavLink, useLocation, useNavigate } from 'react-router-dom'
import { useState } from 'react'
import { useAuth } from '../../hooks/useAuth.js'
import ChatUnreadBadge from '../chat/ChatUnreadBadge.jsx'
import NotificationBell from '../notification/NotificationBell.jsx'
import Brand from '../ui/Brand.jsx'
import Icon from '../ui/Icon.jsx'
import Drawer from '../ui/Drawer.jsx'
import AccountMenu from './AccountMenu.jsx'
const links = [['/','Trang chủ'],['/doctors','Bác sĩ'],['/specialties','Chuyên khoa'],['/huong-dan','Hướng dẫn đặt khám']]
export default function Header() {
  const auth = useAuth(), navigate = useNavigate(), location = useLocation()
  const [menu, setMenu] = useState(false), [error, setError] = useState('')
  const workspace = /^\/(admin|doctor|patient|account|chat|notifications)(\/|$)/.test(location.pathname)
  const canBook = !auth.isAuthenticated || auth.roles.includes('Patient')
  async function logout() {
    try { await auth.logout(); setMenu(false); navigate('/login') }
    catch { setError('Chưa thể xác nhận đăng xuất trên máy chủ. Vui lòng thử lại.'); navigate('/login') }
  }
  const navigation = () => links.map(([to,label]) => <NavLink key={to} to={to} end={to === '/'} onClick={() => setMenu(false)}>{label}</NavLink>)
  return <><a className="bc-skip-link" href="#main-content">Bỏ qua điều hướng</a>
    <div className="bc-topbar"><div className="bc-container"><span><Icon name="shield" size={14} />Chủ động đặt lịch, thuận tiện chăm sóc</span><Link to="/huong-dan">Hướng dẫn sử dụng<Icon name="arrow" size={14} /></Link></div></div>
    <header className={'bc-site-header' + (workspace ? ' bc-workspace-header' : '')}>
      <div className="bc-header-main bc-container"><Brand /><div className="bc-header-promise"><Icon name="calendar" /><span>Đặt lịch trực tuyến<strong>Chọn giờ khám phù hợp</strong></span></div>
        <div className="bc-header-actions">{auth.isAuthenticated ? <><ChatUnreadBadge /><NotificationBell /><AccountMenu auth={auth} logout={logout} /></> :
          <><Link className="bc-login-link" to="/login"><Icon name="user" size={18} />Đăng nhập</Link><Link className="bc-button bc-button-soft bc-register-link" to="/register">Đăng ký</Link></>}
          <button type="button" className="bc-menu-toggle bc-icon-button" aria-label="Mở menu điều hướng" aria-expanded={menu} onClick={() => setMenu(true)}><Icon name="menu" /></button>
        </div>
      </div>
      {!workspace && <div className="bc-header-bottom"><div className="bc-container"><nav className="bc-desktop-nav" aria-label="Điều hướng chính">{navigation()}</nav>{canBook && <Link className="bc-button bc-header-book" to="/doctors"><Icon name="calendar" size={19} />Đặt lịch khám</Link>}</div></div>}
    </header>
    {menu && <Drawer title="Điều hướng BookingCare" onClose={() => setMenu(false)}><nav className="bc-mobile-nav" aria-label="Điều hướng trên điện thoại">{navigation()}{canBook && <Link to="/doctors" onClick={() => setMenu(false)}>Đặt lịch khám</Link>}{!auth.isAuthenticated && <><Link to="/login" onClick={() => setMenu(false)}>Đăng nhập</Link><Link to="/register" onClick={() => setMenu(false)}>Đăng ký tài khoản</Link></>}</nav></Drawer>}
    {error && <p role="alert" className="bc-container alert error">{error}</p>}
  </>
}
