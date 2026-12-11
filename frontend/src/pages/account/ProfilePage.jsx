import { Link, useLocation } from 'react-router-dom'
import { bookingReturnUrl } from '../../utils/bookingReturnUrl.js'
import { useUserProfile } from '../../hooks/useUserProfile.js'
import ProfileForm from '../../components/user/ProfileForm.jsx'
import AvatarUploader from '../../components/user/AvatarUploader.jsx'
export default function ProfilePage() {
  const returnTo = bookingReturnUrl(useLocation().state?.returnTo)
  const p = useUserProfile()
  if (p.loading) return <p role="status">Đang tải hồ sơ…</p>
  if (p.error) return <p role="alert">{p.error}</p>
  if (!p.profile) return null
  const u = p.profile
  return <main className="wide-card">{returnTo && <p><Link to={returnTo}>Quay lại đặt lịch</Link></p>}<h1>Hồ sơ cá nhân</h1><p>{u.email}</p>
    <p>Vai trò: {u.roles.join(', ')} · Tham gia {new Date(u.createdAt + (u.createdAt.endsWith('Z') ? '' : 'Z')).toLocaleDateString('vi-VN')}</p>
    <ProfileForm profile={u} onSave={p.update} /><AvatarUploader profile={u} onUpload={p.upload} onRemove={p.remove} /></main>
}

