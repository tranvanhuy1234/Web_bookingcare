import { authReturnUrl } from '../../utils/authReturnUrl.js'
import { Link, useNavigate, useLocation } from 'react-router-dom'
import RegisterForm from '../../components/auth/RegisterForm.jsx'
import { authService } from '../../services/authService.js'
export default function RegisterPage() {
  const navigate = useNavigate(), location = useLocation()
  return <><p className="eyebrow">BẮT ĐẦU CÙNG BOOKINGCARE</p><h2>Tạo tài khoản</h2><p>Đăng ký tài khoản bệnh nhân và đăng nhập ngay sau khi hoàn tất.</p>
    <RegisterForm onSubmit={async values => {
      const result = await authService.register(values)
      navigate('/login', { replace: true, state: { returnTo: authReturnUrl(location.state?.returnTo), email: values.email, notice: result.message || 'Đăng ký tài khoản thành công. Bạn có thể đăng nhập ngay.' } })
    }} />
    <div className="form-links"><Link to="/login" state={{ returnTo: authReturnUrl(location.state?.returnTo) }}>Đã có tài khoản? Đăng nhập</Link></div></>
}

