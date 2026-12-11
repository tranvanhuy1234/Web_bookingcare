import { useEffect, useRef, useState } from 'react'
import Modal from '../common/Modal.jsx'
import ConfirmDialog from '../common/ConfirmDialog.jsx'
import SpecialtyPicker from './SpecialtyPicker.jsx'
import { doctorService } from '../../services/doctorService.js'
export default function ManageDoctorSpecialtiesModal({ doctor, onClose, onSaved }) {
  const [links, setLinks] = useState(doctor.specialties), [selected, setSelected] = useState([]), [pending, setPending] = useState(null), [busy, setBusy] = useState(false), [error, setError] = useState('')
  const sending = useRef(false)
  useEffect(() => {
    const c = new AbortController(); doctorService.specialties(doctor.id, c.signal).then(v => { if (!c.signal.aborted) setLinks(v) }).catch(e => { if (!c.signal.aborted) setError(e.message) }); return () => c.abort()
  }, [doctor.id])
  async function confirm() {
    if (sending.current) return
    sending.current = true; setBusy(true); setError('')
    try {
      if (pending.action === 'assign') await doctorService.assign(doctor.id, pending.id)
      else if (pending.action === 'primary') await doctorService.primary(doctor.id, pending.id)
      else await doctorService.remove(doctor.id, pending.id)
      setLinks(await doctorService.specialties(doctor.id)); setPending(null); setSelected([])
    } catch (e) { setError(e.message) } finally { sending.current = false; setBusy(false) }
  }
  if (pending) return <ConfirmDialog title="Thay đổi chuyên khoa bác sĩ" busy={busy} error={error} onClose={() => setPending(null)} onConfirm={confirm}>
    {pending.action === 'assign' ? 'Gán' : pending.action === 'primary' ? 'Chọn làm chuyên khoa chính' : 'Thu hồi'} chuyên khoa {pending.name}? Lịch sử liên kết được giữ lại.</ConfirmDialog>
  return <Modal title="Chuyên khoa bác sĩ" busy={busy} onClose={() => { onSaved(); onClose() }}>{error && <p role="alert">{error}</p>}
    {links.map(s => <div className="role-row" key={s.id}><strong>{s.name}{s.isPrimary && s.isActive ? ' · Chính' : ''}</strong><small>{s.isActive ? 'Đang gán' : 'Đã thu hồi'}{!s.specialtyIsActive || s.specialtyIsDeleted ? ' · Chuyên khoa chưa hoạt động' : ''}</small>
      {s.isActive && <><button disabled={busy || s.isPrimary || !s.specialtyIsActive || s.specialtyIsDeleted} onClick={() => setPending({ action: 'primary', ...s })}>Đặt làm chính</button>
        <button disabled={busy || (doctor.isActive && (s.isPrimary || links.filter(x => x.isActive).length <= 1))} onClick={() => setPending({ action: 'remove', ...s })}>Thu hồi chuyên khoa</button></>}</div>)}
    <SpecialtyPicker selected={selected} onChange={items => setSelected(items.slice(-1))} disabled={busy} />
    <button disabled={busy || selected.length !== 1 || links.some(s => s.id === selected[0]?.id && s.isActive)} onClick={() => setPending({ action: 'assign', ...selected[0] })}>Gán chuyên khoa</button>
    <p className="hint">Bác sĩ hoạt động phải giữ ít nhất một chuyên khoa. Muốn thu hồi chuyên khoa chính, hãy chọn chuyên khoa chính khác trước.</p></Modal>
}

