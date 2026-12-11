import { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { useUsers } from '../../hooks/useUsers.js'
import { useAuth } from '../../hooks/useAuth.js'
import { userService, avatarUrl } from '../../services/userService.js'
import { roleService } from '../../services/roleService.js'
import UserFilters from '../../components/user/UserFilters.jsx'
import UserStatusBadge from '../../components/user/UserStatusBadge.jsx'
import EditUserModal from '../../components/user/EditUserModal.jsx'
import ManageRolesModal from '../../components/user/ManageRolesModal.jsx'
import ConfirmDialog from '../../components/common/ConfirmDialog.jsx'
import Pagination from '../../components/common/Pagination.jsx'
const labels = { activate: 'Kích hoạt', deactivate: 'Vô hiệu hóa', unlock: 'Mở khóa', delete: 'Xóa mềm', restore: 'Khôi phục' }
export default function ManageUsersPage() {
  const state = useUsers(), auth = useAuth()
  const [roles, setRoles] = useState([]), [modal, setModal] = useState(null), [busy, setBusy] = useState(false), [error, setError] = useState('')
  useEffect(() => { const c = new AbortController(); roleService.getRoles(c.signal).then(setRoles).catch(e => { if (!c.signal.aborted) setError(e.message) }); return () => c.abort() }, [])
  async function confirm() {
    if (busy) return
    setBusy(true); setError('')
    try { await userService.changeState(modal.user.id, modal.action); state.reload(); setModal(null) }
    catch (e) { setError(e.message) } finally { setBusy(false) }
  }
  return <main><h1>Quản lý người dùng</h1><UserFilters query={state.query} change={state.change} roles={roles} />
    {(state.error || (!modal && error)) && <p role="alert">{state.error || error}</p>}{state.loading ? <p role="status">Đang tải người dùng…</p> : state.result?.items.length === 0 ? <p>Không có tài khoản phù hợp.</p> :
      <div className="table-scroll"><table><thead><tr><th>Người dùng</th><th>Liên hệ</th><th>Vai trò</th><th>Trạng thái</th><th>Ngày tạo / đăng nhập</th><th>Thao tác</th></tr></thead>
        <tbody>{state.result?.items.map(u => <tr key={u.id}><td>{avatarUrl(u.avatarUrl) && <img className="avatar" src={avatarUrl(u.avatarUrl)} alt="" />}<Link to={'/admin/users/' + u.id}>{u.fullName}</Link></td><td>{u.email}<br />{u.phoneNumber || '—'}</td><td>{u.roles.join(', ')}</td><td><UserStatusBadge user={u} /></td><td>{u.createdAt}<br />{u.lastLoginAt || 'Chưa đăng nhập'}</td><td className="actions">
          <Link to={'/admin/users/' + u.id}>Chi tiết</Link>{!u.isDeleted && <><button onClick={() => setModal({ action: 'edit', user: u })}>Sửa</button><button onClick={() => setModal({ action: 'roles', user: u })}>Vai trò</button></>}
          {(u.isDeleted ? ['restore'] : [...(!u.isActive ? ['activate'] : u.id !== auth.user.id ? ['deactivate'] : []), ...(u.isLocked ? ['unlock'] : []), ...(u.id !== auth.user.id ? ['delete'] : [])]).map(action => <button key={action} onClick={() => { setError(''); setModal({ action, user: u }) }}>{labels[action]}</button>)}
        </td></tr>)}</tbody></table></div>}
    <Pagination result={state.result} disabled={state.loading} onChange={v => state.change('pageNumber', v)} />
    {modal?.action === 'edit' && <EditUserModal user={modal.user} onClose={() => setModal(null)} onSaved={state.reload} />}
    {modal?.action === 'roles' && <ManageRolesModal user={modal.user} onClose={() => setModal(null)} onSaved={state.reload} />}
    {modal && labels[modal.action] && <ConfirmDialog title={labels[modal.action]} busy={busy} error={error} onClose={() => setModal(null)} onConfirm={confirm}>
      {labels[modal.action]} tài khoản {modal.user.fullName}? {['delete','deactivate'].includes(modal.action) ? 'Toàn bộ phiên sẽ bị thu hồi. Xóa mềm giữ lại dữ liệu và lịch sử.' : modal.action === 'restore' ? 'Tài khoản được khôi phục ở trạng thái ngừng hoạt động. Cần kích hoạt riêng.' : 'Thao tác không khôi phục phiên cũ .'}
    </ConfirmDialog>}
  </main>
}

