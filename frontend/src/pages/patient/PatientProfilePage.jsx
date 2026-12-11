import { bookingReturnUrl } from '../../utils/bookingReturnUrl.js'
import { Link, useLocation } from 'react-router-dom'
import { useState } from 'react'
import { patientService } from '../../services/patientService.js'
import { useProfileDetail } from '../../hooks/useProfileQueries.js'
import ProfileSummary from '../../components/common/ProfileSummary.jsx'
import PatientFields from '../../components/patient/PatientFields.jsx'
function PatientProfileForm({ profile, onSaved }) {
  const [value, setValue] = useState({ dateOfBirth: profile.dateOfBirth, gender: profile.gender, address: profile.address }), [busy, setBusy] = useState(false), [error, setError] = useState('')
  async function submit(e) {
    e.preventDefault(); if (busy) return; setBusy(true); setError('')
    try { await patientService.updateMe(value); onSaved() } catch (e) { setError(e.message) } finally { setBusy(false) }
  }
  return <form onSubmit={submit}><PatientFields value={value} onChange={setValue} disabled={busy} />{error && <p role="alert">{error}</p>}<button disabled={busy}>Lưu hồ sơ bệnh nhân</button></form>
}
export default function PatientProfilePage() {
  const returnTo = bookingReturnUrl(useLocation().state?.returnTo)
  const state = useProfileDetail(patientService.me), [notice, setNotice] = useState('')
  if (state.loading) return <main>{returnTo && <p><Link to={returnTo}>Quay lại đặt lịch</Link></p>}<p role="status">Đang tải hồ sơ bệnh nhân…</p></main>
  if (state.error) return <main><p role="alert">{state.error.message}</p></main>
  const p = state.data
  return <main><ProfileSummary profile={p} /><h2>Hồ sơ bệnh nhân của tôi</h2><label>Hoàn thiện hồ sơ <progress max="100" value={p.profileCompletionPercentage} /></label><p>{p.profileCompletionPercentage}% · {p.age == null ? 'Chưa cung cấp ngày sinh' : p.age + ' tuổi'}</p>
    <p><Link to="/account/profile" state={{ returnTo }}>Cập nhật họ tên, điện thoại và ảnh đại diện</Link></p>{notice && <p role="status">{notice}</p>}
    <PatientProfileForm profile={p} onSaved={() => { setNotice('Đã lưu hồ sơ bệnh nhân.'); state.reload() }} /></main>
}

