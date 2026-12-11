import AuthForm from './AuthForm.jsx'
export default function RegisterForm({ onSubmit }) {
  return <AuthForm mode="register" submitLabel="Tạo tài khoản bệnh nhân" onSubmit={onSubmit} fields={[
    { name: 'fullName', label: 'Họ và tên', autoComplete: 'name', maxLength: 100 },
    { name: 'email', label: 'Email', type: 'email', autoComplete: 'email', maxLength: 255 },
    { name: 'phoneNumber', label: 'Số điện thoại (không bắt buộc)', type: 'tel', autoComplete: 'tel', required: false, maxLength: 20 },
    { name: 'password', label: 'Mật khẩu', type: 'password', autoComplete: 'new-password', maxLength: 128 },
    { name: 'confirmPassword', label: 'Xác nhận mật khẩu', type: 'password', autoComplete: 'new-password', maxLength: 128 },
  ]} />
}
