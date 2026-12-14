import { useEffect,useId,useRef,useState } from 'react'
import Icon from '../ui/Icon.jsx'
import { addDays,calendarRange,datesInRange,moveCalendar,weekday } from '../../utils/dateUtils.js'
import { bookingDayAllowed,bookingMonth,bookingWeekday,fullBookingDate } from '../../utils/bookingDateUtils.js'
function CalendarDialog({date,min,max,onChange,onClose}){
 const safe=date<min?min:date>max?max:date
 const [month,setMonth]=useState(()=>calendarRange(safe,'month').fromDate),[draft,setDraft]=useState(safe),dialog=useRef(null),focusDate=useRef(safe),title=useId(),inputId=useId()
 const range=calendarRange(month,'month'),days=datesInRange(range.fromDate,range.toDate),offset=(weekday(range.fromDate)+6)%7
 const minMonth=calendarRange(min,'month').fromDate,maxMonth=calendarRange(max,'month').fromDate
 useEffect(()=>{const node=dialog.current;node.showModal();return ()=>node.close()},[])
 useEffect(()=>{if(focusDate.current){dialog.current.querySelector('[data-date="'+focusDate.current+'"]')?.focus();focusDate.current=null}},[month])
 function keydown(e,current){
  const amount={ArrowLeft:-1,ArrowRight:1,ArrowUp:-7,ArrowDown:7}[e.key]
  if(!amount)return
  e.preventDefault();const next=addDays(current,amount);if(!bookingDayAllowed(next,min,max))return
  const nextMonth=calendarRange(next,'month').fromDate
  if(nextMonth!==month){focusDate.current=next;setMonth(nextMonth)}else dialog.current.querySelector('[data-date="'+next+'"]')?.focus()
 }
 return <dialog ref={dialog} className="modal bc-date-dialog" aria-labelledby={title} onCancel={e=>{e.preventDefault();onClose()}}>
  <div className="bc-calendar-top"><h2 id={title}>{bookingMonth(month)}</h2><button type="button" className="bc-icon-button" aria-label="Đóng lịch" onClick={onClose}><Icon name="close" size={20}/></button></div>
  <div className="bc-calendar-month-nav"><button type="button" className="secondary" aria-label="Tháng trước" disabled={month<=minMonth} onClick={()=>setMonth(moveCalendar(month,'month',-1))}><Icon name="chevron" className="bc-chevron-back" size={18}/></button><span>Chọn một ngày khám</span><button type="button" className="secondary" aria-label="Tháng sau" disabled={month>=maxMonth} onClick={()=>setMonth(moveCalendar(month,'month',1))}><Icon name="chevron" size={18}/></button></div>
  <div className="bc-month-weekdays" aria-hidden="true">{['T2','T3','T4','T5','T6','T7','CN'].map(d=><span key={d}>{d}</span>)}</div>
  <div className="bc-month-days" role="group" aria-label="Ngày trong tháng">{Array.from({length:offset},(_,i)=><span key={'blank'+i}/>)}
   {days.map(day=><button key={day} data-date={day} type="button" aria-label={fullBookingDate(day)} aria-pressed={date===day} disabled={!bookingDayAllowed(day,min,max)} className={day===min?'is-today':''} onKeyDown={e=>keydown(e,day)} onClick={()=>{onChange(day);onClose()}}>{Number(day.slice(-2))}</button>)}
  </div><div className="bc-calendar-date-entry"><label htmlFor={inputId}>Ngày khám<input id={inputId} type="date" min={min} max={max} value={draft} onChange={e=>setDraft(e.target.value)}/></label><button type="button" className="secondary" disabled={!bookingDayAllowed(draft,min,max)} onClick={()=>{onChange(draft);onClose()}}>Xem lịch ngày này</button></div><p className="hint">Giờ Việt Nam · Chọn ngày để xem lịch. Dùng phím mũi tên để di chuyển trong lịch.</p>
 </dialog>
}
export default function BookingDatePicker({date,min,max,onChange,disabled=false,open,onOpen,onClose}){
 const candidate=addDays(date,-2),lastStart=addDays(max,-4),start=candidate<min?min:candidate>lastStart?(lastStart<min?min:lastStart):candidate
 const quick=Array.from({length:5},(_,i)=>addDays(start,i)).filter(d=>d<=max)
 return <section className="bc-booking-dates" aria-label="Chọn ngày khám"><div className="bc-booking-section-title"><h3>Chọn ngày khám</h3><button type="button" className="text-button" disabled={disabled||date===min} onClick={()=>onChange(min)}>Hôm nay</button></div>
  <div className="bc-day-navigation"><button type="button" className="bc-icon-button" aria-label="Ngày trước" disabled={disabled||date<=min} onClick={()=>onChange(addDays(date,-1))}><Icon name="chevron" className="bc-chevron-back" size={19}/></button><button type="button" className="bc-day-calendar-trigger" disabled={disabled} onClick={onOpen} aria-label="Mở lịch tháng" aria-haspopup="dialog" aria-expanded={open}><strong aria-live="polite" data-selected-date={date}>{fullBookingDate(date)}</strong><Icon name="calendar" size={18}/></button><button type="button" className="bc-icon-button" aria-label="Ngày tiếp theo" disabled={disabled||date>=max} onClick={()=>onChange(addDays(date,1))}><Icon name="chevron" size={19}/></button></div>
  <div className="bc-quick-dates" aria-label="Chọn nhanh ngày khám">{quick.map(day=><button type="button" key={day} aria-label={'Chọn '+fullBookingDate(day)} aria-pressed={day===date} disabled={disabled} onClick={()=>onChange(day)}><span>{day===min?'Hôm nay':bookingWeekday(day)}</span><strong>{day.slice(8)+'/'+day.slice(5,7)}</strong></button>)}</div>
  {open&&<CalendarDialog date={date} min={min} max={max} onChange={onChange} onClose={onClose}/>}
 </section>
}
