export default function TimeRangeInput({ ranges, onChange, disabled }) {
  return <fieldset disabled={disabled}><legend>Khoảng giờ làm việc</legend>{ranges.map((r, i) => <div className="time-range" key={i}>
    <label>Bắt đầu {i + 1}<input type="time" required step="1800" min="06:00" max="21:30" value={r.startTime} onChange={e => onChange(ranges.map((v, n) => n === i ? { ...v, startTime: e.target.value } : v))} /></label>
    <label>Kết thúc {i + 1}<input type="time" required step="1800" min="06:30" max="22:00" value={r.endTime} onChange={e => onChange(ranges.map((v, n) => n === i ? { ...v, endTime: e.target.value } : v))} /></label>
    <button type="button" disabled={ranges.length === 1} onClick={() => onChange(ranges.filter((_, n) => n !== i))}>Xóa khoảng {i + 1}</button>
  </div>)}<button type="button" disabled={ranges.length >= 32} onClick={() => onChange([...ranges, { startTime: '', endTime: '' }])}>Thêm khoảng giờ</button></fieldset>
}
