import { useState } from 'react'
import { specialtyService } from '../../services/specialtyService.js'
import ConfirmDialog from '../common/ConfirmDialog.jsx'
import SpecialtyFormModal from './SpecialtyFormModal.jsx'
const labels = { activate: 'Kích hoạt', deactivate: 'Ngừng hoạt động', delete: 'Xóa mềm', restore: 'Khôi phục' }
export default function SpecialtyActions({ specialty, onSaved, allowEdit = true }) {
  const [action, setAction] = useState(null), [busy, setBusy] = useState(false), [error, setError] = useState('')
  async function confirm() {
    if (busy) return
    setBusy(true); setError('')
    try { await specialtyService.changeState(specialty.id, action); setAction(null); onSaved() } catch (e) { setError(e.message) } finally { setBusy(false) }
  }
  return <div className="actions">{allowEdit && !specialty.isDeleted && <button onClick={() => setAction('edit')}>Chỉnh sửa</button>}
    {(specialty.isDeleted ? ['restore'] : [specialty.isActive ? 'deactivate' : 'activate', 'delete']).map(key => <button key={key} onClick={() => { setError(''); setAction(key) }}>{labels[key]}</button>)}
    {action === 'edit' && <SpecialtyFormModal specialty={specialty} onClose={() => setAction(null)} onSaved={onSaved} />}
    {action && action !== 'edit' && <ConfirmDialog title={labels[action]} error={error} busy={busy} onClose={() => setAction(null)} onConfirm={confirm}>
      {action === 'restore' ? 'Chuyên khoa được khôi phục ở trạng thái ngừng hoạt động. Cần kích hoạt riêng để hiển thị công khai.' : action === 'activate' ? 'Chuyên khoa sẽ hiển thị công khai.' : 'Chuyên khoa sẽ bị ẩn khỏi danh sách công khai. Dữ liệu lịch sử và hình ảnh vẫn được giữ. Hệ thống kiểm tra bác sĩ và lịch hẹn trước khi thực hiện.'}
    </ConfirmDialog>}
  </div>
}

