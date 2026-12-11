import { authReturnUrl } from '../../utils/authReturnUrl.js'
import { Link, useLocation, useNavigate } from 'react-router-dom'
import LoginForm from '../../components/auth/LoginForm.jsx'
import { useAuth } from '../../hooks/useAuth.js'
import { roleHome } from '../../constants/roles.js'
export default function LoginPage() {
  const auth = useAuth(), navigate = useNavigate(), location = useLocation()
  return <><p className="eyebrow">TÀI KHOẢN CỦA BẠN</p><h2>Đăng nhập</h2><p>Chào mừng bạn trở lại BookingCare.</p>
    {location.state?.notice && <div role="status" className="alert success">{location.state.notice}</div>}
    <LoginForm initialEmail={location.state?.email || ''} onSubmit={async values => { const result = await auth.login(values); navigate(authReturnUrl(location.state?.returnTo) || roleHome(result.user.roles), { replace: true }) }} />
    <div className="form-links"><Link to="/forgot-password">Quên mật khẩu?</Link><Link to="/register" state={{ returnTo: authReturnUrl(location.state?.returnTo) }}>Tạo tài khoản</Link></div></>
}
