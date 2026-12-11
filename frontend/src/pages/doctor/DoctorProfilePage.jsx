import { useState } from 'react'
import { doctorService } from '../../services/doctorService.js'
import { useProfileDetail } from '../../hooks/useProfileQueries.js'
import ProfileSummary from '../../components/common/ProfileSummary.jsx'
function BiographyForm({ profile, onSaved }) {
  const [biography, setBiography] = useState(profile.biography || ''), [error, setError] = useState(''), [busy, setBusy] = useState(false), [success, setSuccess] = useState('')
  async function submit(e) {
    e.preventDefault(); if (busy) return; setBusy(true); setError('')
    try { await doctorService.biography({ biography }); setSuccess('Đã lưu tiểu sử.'); onSaved() } catch (e) { setError(e.message) } finally { setBusy(false) }
  }
  return <form onSubmit={submit}><label>Tiểu sử của tôi<textarea maxLength={10000} rows={6} value={biography} onChange={e => setBiography(e.target.value)} /></label>{error && <p role="alert">{error}</p>}{success && <p role="status">{success}</p>}<button disabled={busy}>Lưu tiểu sử</button></form>
}
export default function DoctorProfilePage() {
  const state = useProfileDetail(doctorService.me)
  if (state.loading) return <main><p role="status">Đang tải hồ sơ bác sĩ…</p></main>
  if (state.error) return <main><p role="alert">{state.error.message}</p></main>
  const d = state.data
  return <main><ProfileSummary profile={d} /><h2>Hồ sơ chuyên môn của tôi</h2><p>{d.qualification || 'Bằng cấp đang cập nhật'} · {d.experienceYears} năm kinh nghiệm</p>
    <p>Giá khám: {Number(d.consultationFee).toLocaleString('vi-VN')} đ</p><p>Chuyên khoa: {d.specialties.filter(s => s.isActive).map(s => s.name + (s.isPrimary ? ' (chính)' : '')).join(', ')}</p>
    <p className="hint">Bằng cấp, kinh nghiệm, giá khám và chuyên khoa do Admin quản lý.</p><BiographyForm profile={d} onSaved={() => {}} /></main>
}

