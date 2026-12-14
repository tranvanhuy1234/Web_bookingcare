import { addDays, isDateKey } from './dateUtils.js'
export function clinicNow(now=new Date()){
 const parts=new Intl.DateTimeFormat('en-CA',{timeZone:'Asia/Ho_Chi_Minh',year:'numeric',month:'2-digit',day:'2-digit',hour:'2-digit',minute:'2-digit',second:'2-digit',hourCycle:'h23'}).formatToParts(now)
 const get=key=>parts.find(p=>p.type===key).value
 return {date:get('year')+'-'+get('month')+'-'+get('day'),time:get('hour')+':'+get('minute')+':'+get('second')}
}
const dateObject=value=>new Date(value+'T00:00:00Z')
export const fullBookingDate=value=>new Intl.DateTimeFormat('vi-VN',{timeZone:'UTC',weekday:'long',day:'2-digit',month:'2-digit',year:'numeric'}).format(dateObject(value))
export const bookingWeekday=value=>new Intl.DateTimeFormat('vi-VN',{timeZone:'UTC',weekday:'short'}).format(dateObject(value))
export const bookingMonth=value=>new Intl.DateTimeFormat('vi-VN',{timeZone:'UTC',month:'long',year:'numeric'}).format(dateObject(value))
export const bookingDayAllowed=(date,today,max=addDays(today,90))=>isDateKey(date)&&date>=today&&date<=max
export function futureBookingSlot(slot,date,now=new Date()){
 const clock=clinicNow(now)
 return Number(slot?.timeSlotId)>0 && /^(?:[01]\d|2[0-3]):[0-5]\d(?::[0-5]\d)?$/.test(slot.startTime||'') && /^(?:[01]\d|2[0-3]):[0-5]\d(?::[0-5]\d)?$/.test(slot.endTime||'') &&
  slot.startTime<slot.endTime && (date>clock.date||date===clock.date&&slot.startTime.padEnd(8,':00')>clock.time)
}
export function slotPeriod(slot){const hour=Number(slot.startTime.slice(0,2));return hour<12?'morning':hour<18?'afternoon':'evening'}
