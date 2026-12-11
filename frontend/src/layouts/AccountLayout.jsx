import { NavLink, Outlet } from 'react-router-dom'
export default function AccountLayout() { return <div><nav className="account-nav"><NavLink to="/account/profile">Hồ sơ</NavLink><NavLink to="/account/change-password">Đổi mật khẩu</NavLink><NavLink to="/account/sessions">Phiên đăng nhập</NavLink></nav><Outlet /></div> }

