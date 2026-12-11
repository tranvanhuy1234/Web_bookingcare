import PasswordInput from '../auth/PasswordInput.jsx'
export default function AccountProfileFields({ value, onChange, disabled }) {
  const fields = [['fullName', 'Họ và tên', 'text'], ['email', 'Email', 'email'], ['phoneNumber', 'Số điện thoại', 'tel']]
  return <>{fields.map(([key, label, type]) => <label key={key}>{label}<input type={type} required={key !== 'phoneNumber'} maxLength={key === 'email' ? 255 : key === 'fullName' ? 100 : 20} value={value[key]} disabled={disabled} onChange={e => onChange({ ...value, [key]: e.target.value })} /></label>)}
    <PasswordInput label="Mật khẩu" id="profile-password" value={value.password} disabled={disabled} required autoComplete="new-password" onChange={e => onChange({ ...value, password: e.target.value })} />
    <PasswordInput label="Xác nhận mật khẩu" id="profile-confirm" value={value.confirmPassword} disabled={disabled} required autoComplete="new-password" onChange={e => onChange({ ...value, confirmPassword: e.target.value })} />
    <p className="hint">Mật khẩu riêng cho tài khoản, từ15–128 ký tự; không có mật khẩu mặc định chung.</p></>
}

