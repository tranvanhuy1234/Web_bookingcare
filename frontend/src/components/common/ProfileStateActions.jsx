import { useState } from 'react'
import ConfirmDialog from './ConfirmDialog.jsx'
export default function ProfileStateActions({ profile, doctor = false, onAction, onSaved }) {
  const [pending, setPending] = useState(null), [busy, setBusy] = useState(false), [error, setError] = useState('')
  const labels = { activate: 'Kích hoạt', deactivate: 'Ngừng hoạt động', delete: 'Xóa mềm', restore: 'Khôi phục' }
  async function confirm() {
    if (busy) return
    setBusy(true); setError('')
    try { await onAction(profile.id, pending); setPending(null); onSaved() } catch (e) { setError(e.message) } finally { setBusy(false) }
  }
  const actions = doctor && profile.isDeleted ? ['restore'] : [profile.isActive ? 'deactivate' : 'activate', ...(doctor ? ['delete'] : [])]
  return <div className="actions">{actions.map(a => <button key={a} onClick={() => { setError(''); setPending(a) }}>{labels[a]}</button>)}
    {pending && <ConfirmDialog title={labels[pending]} error={error} busy={busy} onClose={() => setPending(null)} onConfirm={confirm}>
      Thay đổi trạng thái hồ sơ {profile.fullName}? Tài khoản, vai trò, hồ sơ khác của cùng User và dữ liệu lịch sử được giữ nguyên. Hệ thống sẽ kiểm tra công việc chưa xử lý; không tự hủy lịch hẹn. {pending === 'restore' ? 'Hồ sơ khôi phục ở trạng thái ngừng hoạt động, cần kích hoạt riêng.' : ''}
    </ConfirmDialog>}</div>
}

