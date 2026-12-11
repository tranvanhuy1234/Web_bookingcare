import AuthForm from './AuthForm.jsx'
export default function LoginForm({ onSubmit, initialEmail = '' }) {
  return <AuthForm mode="login" initialValues={{ email: initialEmail }} submitLabel="Đăng nhập" onSubmit={onSubmit} fields={[
    { name: 'email', label: 'Email', type: 'email', autoComplete: 'username', maxLength: 255 },
    { name: 'password', label: 'Mật khẩu', type: 'password', autoComplete: 'current-password', maxLength: 128 },
  ]} />
}
