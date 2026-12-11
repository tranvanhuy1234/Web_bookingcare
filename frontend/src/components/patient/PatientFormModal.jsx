import { useRef, useState } from 'react'
import Modal from '../common/Modal.jsx'
import AccountProfileFields from '../common/AccountProfileFields.jsx'
import PatientFields from './PatientFields.jsx'
import { patientService } from '../../services/patientService.js'
export default function PatientFormModal({ patient, onClose, onSaved }) {
  const [mode, setMode] = useState('new'), [userId, setUserId] = useState('')
  const [account, setAccount] = useState({ fullName: '', email: '', phoneNumber: '', password: '', confirmPassword: '' })
  const [profile, setProfile] = useState({ dateOfBirth: patient?.dateOfBirth || null, gender: patient?.gender ?? null, address: patient?.address || null })
  const [busy, setBusy] = useState(false), [error, setError] = useState(''), sending = useRef(false)
  async function submit(e) {
    e.preventDefault(); if (sending.current) return
    if (!patient && mode === 'existing' && (!Number.isInteger(Number(userId)) || Number(userId) < 1)) { setError('UserId không hợp lệ.'); return }
    if (!patient && mode === 'new' && (account.password.length < 15 || account.password !== account.confirmPassword)) { setError('Mật khẩu phải từ15 ký tự và xác nhận khớp.'); return }
    sending.current = true; setBusy(true); setError('')
    try {
      let result
      if (patient) { await patientService.update(patient.id, profile); result = { id: patient.id, userId: patient.userId, roleAdded: false } }
      else result = mode === 'existing' ? await patientService.fromUser(Number(userId), profile) : await patientService.create({ account, profile })
      setAccount(a => ({ ...a, password: '', confirmPassword: '' })); onSaved(result); onClose()
    } catch (e) { setError(e.message) } finally { sending.current = false; setBusy(false) }
  }
  return <Modal title={patient ? 'Cập nhật hồ sơ bệnh nhân' : 'Tạo bệnh nhân'} busy={busy} onClose={onClose}><form onSubmit={submit}>
    {!patient && <><label>Nguồn tài khoản<select value={mode} onChange={e => setMode(e.target.value)}><option value="new">Tài khoản mới</option><option value="existing">User hiện có</option></select></label>
      {mode === 'new' ? <AccountProfileFields value={account} onChange={setAccount} disabled={busy} /> : <><label>UserId hiện có<input type="number" min="1" required value={userId} onChange={e => setUserId(e.target.value)} /></label><p>Không đổi mật khẩu hoặc mất Role Doctor. Thêm Role Patient sẽ thu hồi phiên.</p></>}</>}
    <PatientFields value={profile} onChange={setProfile} disabled={busy} />{error && <p role="alert">{error}</p>}<button disabled={busy}>{busy ? 'Đang lưu…' : 'Lưu bệnh nhân'}</button></form></Modal>
}

