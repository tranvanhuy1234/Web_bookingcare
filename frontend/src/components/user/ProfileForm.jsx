import { useState } from 'react'
export default function ProfileForm({ profile, onSave }) {
  const [fullName, setName] = useState(profile.fullName), [phoneNumber, setPhone] = useState(profile.phoneNumber || '')
  const [busy, setBusy] = useState(false), [error, setError] = useState(''), [success, setSuccess] = useState('')
  async function save(e) {
    e.preventDefault(); if (busy) return
    if (!fullName.trim() || fullName.length > 100 || phoneNumber.length > 20) { setError('Kiểm tra họ tên và số điện thoại.'); return }
    setBusy(true); setError(''); setSuccess('')
    try { await onSave({ fullName, phoneNumber: phoneNumber || null }); setSuccess('Đã lưu thông tin.') }
    catch (e) { setError(e.message) } finally { setBusy(false) }
  }
  return <form onSubmit={save}><label>Họ và tên<input required maxLength={100} value={fullName} onChange={e => setName(e.target.value)} /></label>
    <label>Số điện thoại<input type="tel" maxLength={20} value={phoneNumber} onChange={e => setPhone(e.target.value)} /></label>
    {error && <p role="alert">{error}</p>}{success && <p role="status">{success}</p>}<button disabled={busy}>Lưu thông tin</button></form>
}

