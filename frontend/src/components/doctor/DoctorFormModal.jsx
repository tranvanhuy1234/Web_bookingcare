import { useRef, useState } from 'react'
import Modal from '../common/Modal.jsx'
import AccountProfileFields from '../common/AccountProfileFields.jsx'
import DoctorFields from './DoctorFields.jsx'
import SpecialtyPicker from './SpecialtyPicker.jsx'
import { doctorService } from '../../services/doctorService.js'
export default function DoctorFormModal({ doctor, onClose, onSaved }) {
  const [step, setStep] = useState(doctor ? 2 : 1), [mode, setMode] = useState('new'), [userId, setUserId] = useState('')
  const [account, setAccount] = useState({ fullName: '', email: '', phoneNumber: '', password: '', confirmPassword: '' })
  const [profile, setProfile] = useState({ qualification: doctor?.qualification || '', experienceYears: doctor?.experienceYears ?? 0, biography: doctor?.biography || '', consultationFee: doctor?.consultationFee ?? 0 })
  const [selected, setSelected] = useState([]), [primary, setPrimary] = useState(''), [busy, setBusy] = useState(false), [error, setError] = useState('')
  const sending = useRef(false)
  function next() {
    setError('')
    if (step === 1 && mode === 'existing' && (!Number.isInteger(Number(userId)) || Number(userId) < 1)) { setError('Nhập UserId hợp lệ.'); return }
    if (step === 1 && mode === 'new' && (!account.fullName.trim() || !account.email.includes('@') || account.password.length < 15 || account.password !== account.confirmPassword)) { setError('Kiểm tra tên, Email và mật khẩu từ15 ký tự, xác nhận khớp.'); return }
    if (step === 2 && (Number(profile.experienceYears) < 0 || Number(profile.experienceYears) > 80 || Number(profile.consultationFee) < 0)) { setError('Kinh nghiệm0–80, giá khám không âm.'); return }
    setStep(s => s + 1)
  }
  async function submit(e) {
    e.preventDefault(); if (sending.current) return
    if (!doctor && step < 3) { next(); return }
    if (!doctor && (selected.length === 0 || !selected.some(s => s.id === Number(primary)))) { setError('Chọn chuyên khoa và một chuyên khoa chính trong danh sách.'); return }
    sending.current = true; setBusy(true); setError('')
    const fields = { ...profile, experienceYears: Number(profile.experienceYears), consultationFee: Number(profile.consultationFee) }
    try {
      let result
      if (doctor) { await doctorService.update(doctor.id, fields); result = { id: doctor.id, userId: doctor.userId, roleAdded: false } }
      else {
        const body = { profile: fields, specialtyIds: selected.map(s => s.id), primarySpecialtyId: Number(primary) }
        result = mode === 'existing' ? await doctorService.fromUser(Number(userId), body) : await doctorService.create({ ...body, account })
      }
      setAccount(a => ({ ...a, password: '', confirmPassword: '' })); onSaved(result); onClose()
    } catch (e) { setError(e.message) } finally { sending.current = false; setBusy(false) }
  }
  return <Modal title={doctor ? 'Cập nhật hồ sơ bác sĩ' : 'Tạo bác sĩ'} busy={busy} onClose={onClose}>
    {!doctor && <p role="status">Bước {step}/3: {step === 1 ? 'Tài khoản' : step === 2 ? 'Chuyên môn' : 'Chuyên khoa'}</p>}
    <form onSubmit={submit}>
      {step === 1 && <><label>Nguồn tài khoản<select value={mode} disabled={busy} onChange={e => setMode(e.target.value)}><option value="new">Tài khoản mới</option><option value="existing">User hiện có</option></select></label>
        {mode === 'new' ? <AccountProfileFields value={account} onChange={setAccount} disabled={busy} /> : <><label>UserId hiện có<input type="number" min="1" required value={userId} onChange={e => setUserId(e.target.value)} /></label><p>Giữ nguyên mật khẩu, vai trò và hồ sơ cũ. Thêm Role Doctor sẽ thu hồi các phiên đăng nhập.</p></>}</>}
      {step === 2 && <DoctorFields value={profile} onChange={setProfile} disabled={busy} />}
      {step === 3 && <><SpecialtyPicker selected={selected} disabled={busy} onChange={setSelected} /><label>Chuyên khoa chính<select required value={primary} onChange={e => setPrimary(e.target.value)}><option value="">Chọn chuyên khoa chính</option>{selected.map(s => <option key={s.id} value={s.id}>{s.name}</option>)}</select></label></>}
      {error && <p role="alert">{error}</p>}
      {!doctor && step > 1 && <button type="button" disabled={busy} onClick={() => setStep(s => s - 1)}>Quay lại</button>}
      {!doctor && step < 3 ? <button type="button" disabled={busy} onClick={next}>Tiếp tục</button> : <button disabled={busy}>{busy ? 'Đang lưu…' : 'Lưu bác sĩ'}</button>}
    </form></Modal>
}

