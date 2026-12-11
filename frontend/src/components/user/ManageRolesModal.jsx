import { useEffect, useState } from 'react'
import Modal from '../common/Modal.jsx'
import ConfirmDialog from '../common/ConfirmDialog.jsx'
import { roleService } from '../../services/roleService.js'
import { userService } from '../../services/userService.js'
import { useAuth } from '../../hooks/useAuth.js'
import { authRuntime } from '../../services/authRuntime.js'
export default function ManageRolesModal({ user, onClose, onSaved }) {
  const auth = useAuth()
  const [assigned, setAssigned] = useState(null), [roles, setRoles] = useState([]), [detail, setDetail] = useState(null)
  const [error, setError] = useState(''), [busy, setBusy] = useState(false), [pending, setPending] = useState(null)
  useEffect(() => {
    const c = new AbortController()
    Promise.all([roleService.getRoles(c.signal), roleService.getUserRoles(user.id, c.signal), userService.getUserById(user.id, c.signal)])
      .then(([r, a, d]) => { if (!c.signal.aborted) { setRoles(r); setAssigned(a); setDetail(d) } }).catch(e => { if (!c.signal.aborted) setError(e.message) })
    return () => c.abort()
  }, [user.id])
  async function execute() {
    if (busy) return
    setBusy(true); setError('')
    try {
      if (pending.remove) await roleService.removeRole(user.id, pending.role.id)
      else await roleService.assignRole(user.id, pending.role.id)
      onSaved()
      if (auth.user.id === user.id) { authRuntime.clear(); return }
      setAssigned(await roleService.getUserRoles(user.id)); setPending(null)
    } catch (e) { setError(e.message) } finally { setBusy(false) }
  }
  if (pending) return <ConfirmDialog title="Thay đổi vai trò" busy={busy} error={error} onClose={() => setPending(null)} onConfirm={execute}>
    {pending.remove ? 'Thu hồi' : 'Gán'} vai trò {pending.role.name}? Toàn bộ phiên đăng nhập của tài khoản này sẽ bị thu hồi.</ConfirmDialog>
  return <Modal title="Quản lý vai trò" busy={busy} onClose={onClose}>{error && <p role="alert">{error}</p>}{!assigned ? <p>Đang tải…</p> : roles.map(role => {
    const entry = assigned.find(a => a.roleId === role.id)
    const missing = !entry && ((role.name === 'Doctor' && !detail?.hasDoctorProfile) || (role.name === 'Patient' && !detail?.hasPatientProfile))
    const disabled = missing || (entry && (assigned.length === 1 || (role.name === 'Admin' && auth.user.id === user.id)))
    return <div className="role-row" key={role.id}><strong>{role.name}</strong>{entry && <small>Đã gán: {entry.assignedAt} · Người gán: {entry.assignedByUserId ?? 'Hệ thống'}</small>}
      {missing && <small>Cần hồ sơ tương ứng đang hoạt động. Việc tạo hồ sơ thuộc giai đoạn 7.</small>}
      <button disabled={disabled || busy} onClick={() => setPending({ role, remove: Boolean(entry) })}>{entry ? 'Thu hồi' : 'Gán vai trò'}</button></div>
  })}</Modal>
}

