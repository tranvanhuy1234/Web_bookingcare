import { useEffect, useState } from 'react'
import { Link, useParams } from 'react-router-dom'
import Avatar from '../../components/ui/Avatar.jsx'
import { userService } from '../../services/userService.js'
import UserStatusBadge from '../../components/user/UserStatusBadge.jsx'
export default function UserDetailPage() {
  const { id } = useParams(), [detail, setDetail] = useState(null), [error, setError] = useState('')
  useEffect(() => {
    const c = new AbortController()
    queueMicrotask(() => { if (!c.signal.aborted) { setDetail(null); setError('') } })
    userService.getUserById(id, c.signal).then(v => { if (!c.signal.aborted) setDetail(v) }).catch(e => { if (!c.signal.aborted) setError(e.message) })
    return () => c.abort()
  }, [id])
  if (error) return <p role="alert">{error}</p>
  if (!detail) return <p role="status">Đang tải chi tiết…</p>
  const u = detail.account
  return <main><Link to="/admin/users">← Danh sách người dùng</Link><h1>{u.fullName}</h1>
    <Avatar name={u.fullName} url={u.avatarUrl} className="bc-user-detail-avatar" />
    <UserStatusBadge user={u} /><dl>{Object.entries({ Email: u.email, 'Điện thoại': u.phoneNumber, 'Vai trò': u.roles.join(', '),
      'Đăng nhập sai': detail.failedLoginAttempts, 'Khóa đến': detail.lockoutEnd, 'Ngày tạo': u.createdAt, 'Ngày cập nhật': detail.updatedAt, 'Đăng nhập gần nhất': u.lastLoginAt, 'Ngày xóa': detail.deletedAt,
      'Hồ sơ bác sĩ': detail.hasDoctorProfile ? 'Có' : 'Không', 'Hồ sơ bệnh nhân': detail.hasPatientProfile ? 'Có' : 'Không' }).map(([k,v]) => <div key={k}><dt>{k}</dt><dd>{v ?? '—'}</dd></div>)}</dl></main>
}

