import { Link } from 'react-router-dom'
import { useScheduleDetail } from '../../hooks/useSchedules.js'
import { dateLabel, datesInRange, weekday } from '../../utils/dateUtils.js'
import TimeSlotGrid from './TimeSlotGrid.jsx'
function ScheduleDay({ schedule }) {
  const state = useScheduleDetail(false, schedule.id)
  return <article className="schedule-day"><h3><Link to={'/doctor/schedules/' + schedule.id}>{dateLabel(schedule.workDate)} · {schedule.isActive ? 'Hoạt động' : 'Ngừng hoạt động'}</Link></h3>
    {state.loading ? <p role="status">Đang tải khung giờ…</p> : state.error ? <p role="alert">{state.error.message}</p> : <TimeSlotGrid slots={state.data.timeSlots} />}
  </article>
}
export default function ScheduleCalendar({ calendar: c, schedules }) {
  const days = datesInRange(c.range.fromDate, c.range.toDate)
  return <section aria-label="Lịch làm việc"><div className="calendar-toolbar">
    <label>Chế độ xem<select value={c.view} onChange={e => c.setView(e.target.value)}><option value="day">Ngày</option><option value="week">Tuần</option><option value="month">Tháng</option></select></label>
    <button onClick={() => c.move(-1)}>Trước</button><button onClick={c.today}>Hôm nay</button><button onClick={() => c.move(1)}>Sau</button>
    <label>Ngày đang xem<input type="date" value={c.date} onChange={e => { if (e.target.value) c.setDate(e.target.value) }} /></label>
    <span>{dateLabel(c.range.fromDate)} – {dateLabel(c.range.toDate)}</span>
  </div>
    {c.view === 'month' ? <div className="schedule-month">{['T2', 'T3', 'T4', 'T5', 'T6', 'T7', 'CN'].map(d => <strong key={d}>{d}</strong>)}
      {Array.from({ length: (weekday(days[0]) + 6) % 7 }, (_, i) => <span key={'empty' + i} />)}
      {days.map(day => { const s = schedules.find(s => s.workDate === day); return <button key={day} className={s ? s.isActive ? 'has-schedule' : 'inactive-schedule' : ''} onClick={() => { c.setDate(day); c.setView('day') }}>
        <span>{Number(day.slice(-2))}</span>{s && <small>{s.totalSlots} giờ · {s.isActive ? 'Hoạt động' : 'Ngừng'}</small>}
      </button> })}
    </div> : <div className={c.view === 'week' ? 'schedule-week' : ''}>{days.map(day => <section key={day}><h2>{dateLabel(day)}</h2>{schedules.filter(s => s.workDate === day).map(s => <ScheduleDay key={s.id} schedule={s} />)}
      {!schedules.some(s => s.workDate === day) && <p>Chưa có lịch.</p>}</section>)}</div>}
  </section>
}
