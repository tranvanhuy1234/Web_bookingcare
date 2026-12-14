import { useEffect, useRef, useState } from 'react'
import { Link, useLocation } from 'react-router-dom'
import { roleHome } from '../../constants/roles.js'
import { avatarUrl } from '../../services/userService.js'
import Icon from '../ui/Icon.jsx'
export default function AccountMenu({ auth, logout }) {
  const ref = useRef(null), location = useLocation(), [failedPhoto,setFailedPhoto] = useState(null)
  useEffect(() => { if (ref.current) ref.current.open = false }, [location.pathname])
  useEffect(() => {
    const outside = e => { if (ref.current && !ref.current.contains(e.target)) ref.current.open = false }
    const escape = e => { if (e.key === 'Escape' && ref.current?.open) { ref.current.open = false; ref.current.querySelector('summary')?.focus() } }
    document.addEventListener('pointerdown', outside); document.addEventListener('keydown', escape)
    return () => { document.removeEventListener('pointerdown', outside); document.removeEventListener('keydown', escape) }
  }, [])
  const photo = avatarUrl(auth.user?.avatarUrl)
  return <details className="bc-account-menu" ref={ref}><summary><span className="bc-header-avatar">{photo && photo !== failedPhoto ? <img src={photo} alt="" onError={() => setFailedPhoto(photo)} /> : <Icon name="user" />}</span><span className="bc-account-name">{auth.user?.fullName || 'Tài khoản'}</span><Icon name="down" size={15} /></summary>
    <div className="bc-account-dropdown"><strong>{auth.user?.fullName || 'Tài khoản của bạn'}</strong><Link to={roleHome(auth.roles)}><Icon name="grid" />Tổng quan tài khoản</Link><Link to="/account/profile"><Icon name="user" />Hồ sơ cá nhân</Link><Link to="/account/sessions"><Icon name="shield" />Phiên đăng nhập</Link><Link to="/account/change-password"><Icon name="lock" />Đổi mật khẩu</Link><button type="button" onClick={logout}><Icon name="logout" />Đăng xuất</button></div>
  </details>
}
