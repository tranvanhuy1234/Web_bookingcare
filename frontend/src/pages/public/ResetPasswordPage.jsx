import { Link, useNavigate } from 'react-router-dom'
import AuthForm from '../../components/auth/AuthForm.jsx'
import { authService } from '../../services/authService.js'
import { useEmailLink } from '../../hooks/useEmailLink.js'
export default function ResetPasswordPage() {
  const link = useEmailLink(), navigate = useNavigate()
  if (!link.token || !link.email) return <><h2>Liên kết không hợp lệ</h2><Link to="/forgot-password">Yêu cầu liên kết mới</Link></>
  return <><h2>Đặt lại mật khẩu</h2><AuthForm mode="reset" submitLabel="Đặt lại mật khẩu" fields={[
    { name: 'newPassword', label: 'Mật khẩu mới', type: 'password', autoComplete: 'new-password', maxLength: 128 },
    { name: 'confirmPassword', label: 'Xác nhận mật khẩu', type: 'password', autoComplete: 'new-password', maxLength: 128 },
  ]} onSubmit={async values => { await authService.resetPassword({ ...values, email: link.email, token: link.token }); navigate('/login', { replace: true, state: { notice: 'Mật khẩu đã được đặt lại. Vui lòng đăng nhập.' } }) }} /></>
}
