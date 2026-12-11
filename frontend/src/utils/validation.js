export function validateForm(mode, values) {
  if (values.email !== undefined && (!/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(values.email.trim()) || values.email.length > 255)) return 'Vui lòng nhập email hợp lệ.'
  if (mode === 'register' && (!values.fullName.trim() || values.fullName.trim().length > 100)) return 'Họ tên bắt buộc, tối đa 100 ký tự.'
  if (values.phoneNumber?.length > 20) return 'Số điện thoại tối đa 20 ký tự.'
  const password = mode === 'register' ? values.password : values.newPassword
  if (password !== undefined) {
    if (password.length < 15 || password.length > 128) return 'Mật khẩu phải từ 15 đến 128 ký tự.'
    if (password !== values.confirmPassword) return 'Xác nhận mật khẩu không khớp.'
    if (/^(.)\1+$/.test(password) || ['passwordpassword', '123456789012345', 'bookingcare123456'].includes(password.toLowerCase())) return 'Mật khẩu quá phổ biến.'
  }
  return ''
}
