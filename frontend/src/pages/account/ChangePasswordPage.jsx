import { useNavigate } from 'react-router-dom'
import AuthForm from '../../components/auth/AuthForm.jsx'
import { authService } from '../../services/authService.js'
export default function ChangePasswordPage() {
  const navigate = useNavigate()
  return <main className="account-card"><h1>Đổi mật khẩu</h1><p>Tất cả phiên đăng nhập sẽ được thu hồi sau khi đổi mật khẩu.</p>
    <AuthForm mode="change" submitLabel="Đổi mật khẩu" fields={[
      { name: 'currentPassword', label: 'Mật khẩu hiện tại', type: 'password', autoComplete: 'current-password' },
      { name: 'newPassword', label: 'Mật khẩu mới', type: 'password', autoComplete: 'new-password', maxLength: 128 },
      { name: 'confirmPassword', label: 'Xác nhận mật khẩu', type: 'password', autoComplete: 'new-password', maxLength: 128 },
    ]} onSubmit={async values => { await authService.changePassword(values); navigate('/login', { replace: true, state: { notice: 'Mật khẩu đã đổi. Vui lòng đăng nhập lại.' } }) }} /></main>
}
