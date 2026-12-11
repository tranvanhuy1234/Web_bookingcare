import { useRef, useState } from 'react'
import Modal from '../common/Modal.jsx'
import { shortTime } from '../../utils/timeUtils.js'
import { dateLabel } from '../../utils/dateUtils.js'
export default function BlockTimeSlotModal({ slots, date, onSubmit, onClose }) {
  const [reason, setReason] = useState(''), [busy, setBusy] = useState(false), [error, setError] = useState(''), lock = useRef(false)
  async function submit(e) {
    e.preventDefault(); if (lock.current || !reason.trim()) return
    lock.current = true; setBusy(true); setError('')
    try { await onSubmit(reason.trim()) } catch (e) { setError(e.message + (e.status === 409 ? ' Hãy tải lại dữ liệu.' : '')) }
    finally { lock.current = false; setBusy(false) }
  }
  return <Modal title="Khóa khung giờ" onClose={onClose} busy={busy}><p>{dateLabel(date)} · {slots.length} khung giờ: {slots.map(s => shortTime(s.startTime)).join(', ')}</p>
    <form onSubmit={submit}><label>Lý do khóa<textarea required maxLength={255} value={reason} disabled={busy} onChange={e => setReason(e.target.value)} /></label>{error && <p role="alert">{error}</p>}<button disabled={busy || !reason.trim()}>Xác nhận khóa</button></form></Modal>
}
