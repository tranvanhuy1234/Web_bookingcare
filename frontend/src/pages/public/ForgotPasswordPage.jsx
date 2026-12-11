import { Link } from 'react-router-dom'
import AuthForm from '../../components/auth/AuthForm.jsx'
import { authService } from '../../services/authService.js'
export default function ForgotPasswordPage() {
  return <><h2>Quên mật khẩu?</h2><p>Nhập email để yêu cầu hướng dẫn khôi phục.</p><AuthForm mode="forgot" submitLabel="Gửi yêu cầu" fields={[{ name: 'email', label: 'Email', type: 'email', autoComplete: 'email' }]}
    onSubmit={async values => (await authService.forgotPassword(values)).message} /><div className="form-links"><Link to="/login">Quay lại đăng nhập</Link></div></>
}
