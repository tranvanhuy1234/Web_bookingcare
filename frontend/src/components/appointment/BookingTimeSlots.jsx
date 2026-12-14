import Icon from '../ui/Icon.jsx'
import { shortTime } from '../../utils/timeUtils.js'
import { futureBookingSlot,slotPeriod } from '../../utils/bookingDateUtils.js'
const periods=[['morning','Buổi sáng','clock'],['afternoon','Buổi chiều','clock'],['evening','Buổi tối','clock']]
export default function BookingTimeSlots({slots,date,now,selectedId,onSelect,disabled=false}){
 return <div className="bc-day-slots">{periods.map(([key,title,icon])=>{
  const rows=slots.filter(s=>slotPeriod(s)===key);if(!rows.length)return null
  return <section key={key} aria-label={title}><h3><Icon name={icon} size={17}/>{title}<small>{rows.length} khung giờ</small></h3><div className="bc-time-grid">{rows.map(t=>{
   const valid=futureBookingSlot(t,date,now),selected=valid&&String(t.timeSlotId)===String(selectedId),label=shortTime(t.startTime)+'–'+shortTime(t.endTime)
   return <label className={'bc-time-slot'+(selected?' is-selected':'')+(!valid?' is-unavailable':'')} key={t.timeSlotId}><input type="radio" name="booking-slot" aria-label={label} checked={selected} disabled={disabled||!valid} onChange={()=>onSelect(String(t.timeSlotId))}/><strong>{label}</strong><small>{selected?<><Icon name="check" size={13}/>Đã chọn</>:valid?'Còn trống':'Đã qua giờ'}</small></label>
  })}</div></section>
 })}</div>
}
