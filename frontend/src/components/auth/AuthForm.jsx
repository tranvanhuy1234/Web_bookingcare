import { useEffect, useRef, useState } from 'react'
import Input from '../common/Input.jsx'
import Button from '../common/Button.jsx'
import ErrorMessage from '../common/ErrorMessage.jsx'
import PasswordInput from './PasswordInput.jsx'
import { validateForm } from '../../utils/validation.js'

export default function AuthForm({ mode, fields, submitLabel, onSubmit, children, initialValues = {} }) {
  const [values, setValues] = useState(() => Object.fromEntries(fields.map(field => [field.name, initialValues[field.name] || ''])))
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  const [success, setSuccess] = useState('')
  const formRef = useRef(null)
  const mounted = useRef(true)
  useEffect(() => { mounted.current = true; formRef.current?.querySelector('input')?.focus(); return () => { mounted.current = false } }, [])
  async function submit(event) {
    event.preventDefault()
    const issue = validateForm(mode, values)
    if (issue) { setError(issue); return }
    setBusy(true); setError(''); setSuccess('')
    try {
      const message = await onSubmit(values)
      if (mounted.current) {
        setSuccess(message || '')
        setValues(old => Object.fromEntries(Object.entries(old).map(([key, value]) => [key, key.toLowerCase().includes('password') ? '' : value])))
      }
    } catch (failure) { if (mounted.current) setError(failure.message) }
    finally { if (mounted.current) setBusy(false) }
  }
  return <form onSubmit={submit} ref={formRef}>
    <ErrorMessage>{error}</ErrorMessage>
    {success && <div className="alert success" role="status">{success}</div>}
    {fields.map(field => {
      const Component = field.type === 'password' ? PasswordInput : Input
      return <Component key={field.name} {...field} id={field.name} name={field.name} value={values[field.name]} required={field.required !== false}
        disabled={busy} onChange={event => setValues(old => ({ ...old, [field.name]: event.target.value }))} />
    })}
    {['register', 'reset', 'change'].includes(mode) && <p className="hint">Dùng 15–128 ký tự. Có thể dùng Unicode, khoảng trắng và cụm từ dễ nhớ; tránh mật khẩu phổ biến.</p>}
    <Button type="submit" loading={busy}>{submitLabel}</Button>
    {children}
  </form>
}
