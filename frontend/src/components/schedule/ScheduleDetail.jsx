import { useRef, useState } from 'react'
import { Link } from 'react-router-dom'
import { scheduleService } from '../../services/scheduleService.js'
import { useScheduleDetail } from '../../hooks/useSchedules.js'
import { dateLabel } from '../../utils/dateUtils.js'
import TimeSlotGrid from './TimeSlotGrid.jsx'
import ScheduleForm from './ScheduleForm.jsx'
import BlockTimeSlotModal from './BlockTimeSlotModal.jsx'
import Modal from '../common/Modal.jsx'
import ConfirmDialog from '../common/ConfirmDialog.jsx'
export default function ScheduleDetail({ admin = false, id }) {
  const s = useScheduleDetail(admin, id)
  if (s.loading) return <p role="status">Đang tải lịch làm việc…</p>
  if (s.error) return <div><p role="alert">{s.error.message}</p><button onClick={s.reload}>Tải lại</button></div>
  return <ScheduleEditor key={s.data.summary.rowVersion} admin={admin} data={s.data} reload={s.reload} />
}
function ScheduleEditor({ admin, data, reload }) {
  const api = admin ? scheduleService.admin : scheduleService.doctor, s = data.summary
  const [note, setNote] = useState(data.note || ''), [selection, setSelection] = useState([]), [blockSlots, setBlock] = useState(null), [adding, setAdding] = useState(false)
  const [confirm, setConfirm] = useState(null), [busy, setBusy] = useState(false), [error, setError] = useState(''), lock = useRef(false)
  const selected = data.timeSlots.filter(t => selection.includes(t.id))
  const versions = slots => slots.map(t => ({ slotId: t.id, rowVersion: t.rowVersion }))
  async function run(action) {
    if (lock.current) return
    lock.current = true; setBusy(true); setError('')
    try { await action(); setSelection([]); setConfirm(null); setBlock(null); setAdding(false); reload() }
    catch (e) { setError(e.message + (e.status === 409 ? ' Vui lòng tải lại; thay đổi chưa được gửi lại tự động.' : '')); throw e }
    finally { lock.current = false; setBusy(false) }
  }
  const handle = action => { run(action).catch(() => {}) }
  const unblock = slots => setConfirm({ title: 'Mở khóa khung giờ', text: 'Mở khóa ' + slots.length + ' khung giờ đã chọn?', action: () => slots.length === 1 ? api.unblock(s.id, slots[0]) : api.batchUnblock(s.id, versions(slots)) })
  return <main><p className="breadcrumb"><Link to={admin ? '/admin/schedules' : '/doctor/schedules'}>Lịch làm việc</Link> / {dateLabel(s.workDate)}</p>
    <h1>Lịch ngày {dateLabel(s.workDate)}</h1><p>{s.doctorName} · {s.isActive ? 'Đang hoạt động' : 'Ngừng hoạt động'}</p>
    <p>{s.totalSlots} khung giờ · {s.availableSlots} còn trống · {s.bookedSlots} có lịch hẹn · {s.blockedSlots} bị khóa · {s.expiredSlots} đã qua</p>
    <p>Các số đếm có thể chồng lấn. Giờ phòng khám Việt Nam.</p>
    {error && <p role="alert">{error}</p>}<button disabled={busy} onClick={reload}>Tải lại dữ liệu</button>
    <form onSubmit={e => { e.preventDefault(); handle(() => api.update(s.id, { note, rowVersion: s.rowVersion })) }}>
      <label>Ghi chú<textarea value={note} maxLength={500} disabled={busy} onChange={e => setNote(e.target.value)} /></label><button disabled={busy}>Lưu ghi chú</button>
    </form>
    <div className="calendar-toolbar"><button disabled={busy} onClick={() => setConfirm({ title: s.isActive ? 'Ngừng hoạt động lịch' : 'Kích hoạt lịch', text: s.isActive ? 'Ẩn toàn bộ giờ khám công khai của lịch này? Lịch hẹn đang chờ xử lý sẽ được bảo vệ.' : 'Kích hoạt lại lịch và giữ nguyên trạng thái khóa của từng khung giờ?', action: () => api.status(s.id, { isActive: !s.isActive, rowVersion: s.rowVersion }) })}>{s.isActive ? 'Ngừng hoạt động' : 'Kích hoạt'}</button>
      <button disabled={busy || !s.isActive} onClick={() => setAdding(true)}>Bổ sung khung giờ</button>
      <button disabled={busy || !selected.length || selected.some(t => t.isBlocked)} onClick={() => setBlock(selected)}>Khóa đã chọn</button>
      <button disabled={busy || !selected.length || selected.some(t => !t.isBlocked)} onClick={() => unblock(selected)}>Mở khóa đã chọn</button>
    </div>
    <TimeSlotGrid slots={data.timeSlots} active={s.isActive} busy={busy} selected={selection} onSelect={id => setSelection(v => v.includes(id) ? v.filter(x => x !== id) : [...v, id])}
      onBlock={t => setBlock([t])} onUnblock={t => unblock([t])} onDelete={t => setConfirm({ title: 'Xóa khung giờ', text: 'Chỉ xóa được khung giờ chưa từng có lịch hẹn. Giữ lại lịch ngày và mọi dữ liệu liên quan.', action: () => api.remove(s.id, t) })} />
    {adding && <Modal title="Bổ sung khung giờ" busy={busy} onClose={() => setAdding(false)}><ScheduleForm add onSubmit={body => run(() => api.add(s.id, { ...body, scheduleRowVersion: s.rowVersion }))} /></Modal>}
    {blockSlots && <BlockTimeSlotModal date={s.workDate} slots={blockSlots} onClose={() => setBlock(null)} onSubmit={reason => run(() => blockSlots.length === 1 ? api.block(s.id, blockSlots[0], reason) : api.batchBlock(s.id, versions(blockSlots), reason))} />}
    {confirm && <ConfirmDialog title={confirm.title} busy={busy} error={error} onClose={() => setConfirm(null)} onConfirm={() => handle(confirm.action)}>{confirm.text}</ConfirmDialog>}
  </main>
}
