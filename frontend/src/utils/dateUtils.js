// Calendar arithmetic only: never interpret a clinic date as the browser's local instant.
export const clinicToday = () => {
  const parts = new Intl.DateTimeFormat('en-CA', { timeZone: 'Asia/Ho_Chi_Minh', year: 'numeric', month: '2-digit', day: '2-digit' }).formatToParts(new Date())
  const p = type => parts.find(v => v.type === type).value
  return p('year') + '-' + p('month') + '-' + p('day')
}
const calendarDate = value => { const [y, m, d] = value.split('-').map(Number); return new Date(Date.UTC(y, m - 1, d)) }
export const dateKey = value => value.toISOString().slice(0, 10)
export const addDays = (value, amount) => { const d = calendarDate(value); d.setUTCDate(d.getUTCDate() + amount); return dateKey(d) }
export const weekday = value => calendarDate(value).getUTCDay()
export const dateLabel = value => value.split('-').reverse().join('/')
export const daysBetween = (from, to) => Math.round((calendarDate(to) - calendarDate(from)) / 86400000)
export const datesInRange = (from, to) => {
  const n = daysBetween(from, to)
  return Number.isFinite(n) && n >= 0 && n <= 365 ? Array.from({ length: n + 1 }, (_, i) => addDays(from, i)) : []
}
export function calendarRange(date, view) {
  if (view === 'day') return { fromDate: date, toDate: date }
  if (view === 'week') { const fromDate = addDays(date, -((weekday(date) + 6) % 7)); return { fromDate, toDate: addDays(fromDate, 6) } }
  const d = calendarDate(date), first = new Date(Date.UTC(d.getUTCFullYear(), d.getUTCMonth(), 1)), last = new Date(Date.UTC(d.getUTCFullYear(), d.getUTCMonth() + 1, 0))
  return { fromDate: dateKey(first), toDate: dateKey(last) }
}
export function moveCalendar(date, view, direction) {
  if (view !== 'month') return addDays(date, (view === 'week' ? 7 : 1) * direction)
  const d = calendarDate(date)
  return dateKey(new Date(Date.UTC(d.getUTCFullYear(), d.getUTCMonth() + direction, 1)))
}
export const isDateKey = value => { if (!/^\d{4}-\d{2}-\d{2}$/.test(value || '')) return false; try { return dateKey(calendarDate(value)) === value } catch { return false } }
