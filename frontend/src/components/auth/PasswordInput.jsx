import { useState } from 'react'
export default function PasswordInput({ label, ...props }) {
  const [visible, setVisible] = useState(false)
  return <div className="field"><label htmlFor={props.id}>{label}</label><span className="password-field"><input {...props} type={visible ? 'text' : 'password'} /><button type="button" className="text-button" aria-label={visible ? 'Ẩn mật khẩu' : 'Hiện mật khẩu'} aria-controls={props.id} onClick={() => setVisible(!visible)}>{visible ? 'Ẩn' : 'Hiện'}</button></span></div>
}
