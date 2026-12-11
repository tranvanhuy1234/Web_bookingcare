import NotificationItem from './NotificationItem.jsx'
import { clinicToday, addDays } from '../../utils/dateUtils.js'
function groupDate(value) {
  const date = new Date(/[Zz]|[+-]\d\d:\d\d$/.test(value) ? value : value + 'Z')
  const p = new Intl.DateTimeFormat('en-CA', { timeZone: 'Asia/Ho_Chi_Minh', year: 'numeric', month: '2-digit', day: '2-digit' }).formatToParts(date)
  return ['year', 'month', 'day'].map(k => p.find(v => v.type === k).value).join('-')
}
export default function NotificationList({ items }) {
  const today = clinicToday(), yesterday = addDays(today, -1)
  const groups = new Map([['Hôm nay', []], ['Hôm qua', []], ['Trước đó', []]])
  items.forEach(n => { const d = groupDate(n.publishedAt); groups.get(d === today ? 'Hôm nay' : d === yesterday ? 'Hôm qua' : 'Trước đó').push(n) })
  return Array.from(groups).filter(([, rows]) => rows.length).map(([label, rows]) => <section key={label}><h2>{label}</h2>{rows.map(n => <NotificationItem key={n.id} notification={n} />)}</section>)
}
