import { useState } from 'react'
import Icon from '../ui/Icon.jsx'
import BookingDatePicker from './BookingDatePicker.jsx'
import BookingTimeSlots from './BookingTimeSlots.jsx'
import { useNextBookingDate } from '../../hooks/useNextBookingDate.js'
import { fullBookingDate } from '../../utils/bookingDateUtils.js'
export default function BookingSchedulePicker({doctorId,date,onDateChange,today,max,specialtyId,availability,selectedId,onSelect,disabled=false}){
 const [calendarOpen,setCalendarOpen]=useState(false),next=useNextBookingDate(doctorId,date,max,specialtyId)
 const chooseDate=day=>{if(!disabled)onDateChange(day)}
 return <div className="bc-schedule-picker"><BookingDatePicker date={date} min={today} max={max} onChange={chooseDate} disabled={disabled} open={calendarOpen} onOpen={()=>setCalendarOpen(true)} onClose={()=>setCalendarOpen(false)}/>
  <section className="bc-booking-times" aria-label="Chọn giờ khám"><div className="bc-booking-section-title"><h3>Chọn giờ khám</h3><span>Giờ Việt Nam</span></div>
  {availability.loading?<div role="status" aria-label="Đang tải khung giờ…"><span className="sr-only">Đang tải khung giờ…</span><div className="bc-slot-skeleton" aria-hidden="true">{Array.from({length:6},(_,i)=><span key={i}/>)}</div></div>:availability.error?<div className="bc-schedule-error" role="alert"><Icon name="info" size={28}/><h4>Chưa thể tải lịch khám</h4><p>{availability.error}</p><button type="button" className="secondary" disabled={disabled} onClick={availability.reload}>Thử lại</button></div>:!availability.slots.length?<div className="bc-schedule-empty"><span><Icon name="calendar" size={34}/></span><h4>Chưa có lịch khám trong ngày này</h4><p>Bạn có thể chọn ngày khác để tiếp tục đặt lịch.</p><div><button type="button" className="secondary" disabled={disabled} onClick={()=>setCalendarOpen(true)}>Chọn ngày khác</button>{date<max&&<button type="button" className="text-button" disabled={disabled||next.loading} onClick={next.search}>{next.loading?'Đang tìm ngày có lịch…':'Xem ngày có lịch tiếp theo'}</button>}</div>
    {next.date&&<button type="button" className="bc-next-available" disabled={disabled} onClick={()=>chooseDate(next.date)}>Chọn {fullBookingDate(next.date)}<Icon name="arrow" size={16}/></button>}
    {next.key&&!next.loading&&!next.date&&!next.error&&<p role="status">Chưa tìm thấy ngày còn giờ khám trong giới hạn đặt lịch.</p>}{next.error&&<p role="alert">{next.error}</p>}
   </div>:<BookingTimeSlots slots={availability.slots} date={date} now={availability.now} selectedId={selectedId} onSelect={onSelect} disabled={disabled}/>}
  </section><p className="bc-booking-slot-note"><Icon name="info" size={16}/>Chọn giờ chưa giữ chỗ. Lịch trống được kiểm tra lại khi xác nhận.</p>
 </div>
}
