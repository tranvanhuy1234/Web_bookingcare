import { shortTime, slotLabels } from '../../utils/timeUtils.js'
export default function TimeSlotGrid({ slots, active = true, selected = [], onSelect, onBlock, onUnblock, onDelete, busy = false }) {
  if (!slots.length) return <p>Chưa có khung giờ.</p>
  return <div className="time-slot-grid">{slots.map(s => {
    const editable = !s.isExpired && !s.isBooked
    return <article key={s.id} className={'time-slot slot-' + s.status.toLowerCase()}>
      <strong>{shortTime(s.startTime)}–{shortTime(s.endTime)}</strong><span>{slotLabels[s.status]}</span>
      {s.blockReason && <p>Lý do: {s.blockReason}</p>}
      {onSelect && <label><input aria-label={'Chọn ' + shortTime(s.startTime)} type="checkbox" checked={selected.includes(s.id)} disabled={busy || !editable || !active} onChange={() => onSelect(s.id)} />Chọn</label>}
      {editable && onBlock && <div className="slot-actions">{s.isBlocked ? <button disabled={busy || !active} onClick={() => onUnblock(s)}>Mở khóa</button> : <button disabled={busy || !active} onClick={() => onBlock(s)}>Khóa</button>}
        <button disabled={busy} onClick={() => onDelete(s)}>Xóa</button></div>}
    </article>
  })}</div>
}
