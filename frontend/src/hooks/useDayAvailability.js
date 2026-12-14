import { useEffect,useMemo,useState } from 'react'
import { scheduleService } from '../services/scheduleService.js'
import { bookingDayAllowed,clinicNow,futureBookingSlot } from '../utils/bookingDateUtils.js'
export function useClinicNow(){
 const [now,setNow]=useState(()=>new Date())
 useEffect(()=>{const timer=setInterval(()=>setNow(new Date()),15000);return ()=>clearInterval(timer)},[])
 return now
}
// Each response belongs to one doctor/date/specialty/reload key. No old slots survive a key change.
export function useDayAvailability(doctorId,date,specialtyId=''){
 const now=useClinicNow(),today=clinicNow(now).date
 const [revision,setRevision]=useState(0),[snapshot,setSnapshot]=useState(null)
 const key=JSON.stringify([String(doctorId),date,String(specialtyId),revision]),valid=bookingDayAllowed(date,today)
 const request=useMemo(()=>({key}),[key])
 useEffect(()=>{
  const controller=new AbortController()
  if(valid&&doctorId)scheduleService.availableSlots(doctorId,date,controller.signal)
   .then(slots=>{if(!controller.signal.aborted)setSnapshot({owner:request,slots,error:''})})
   .catch(e=>{if(!controller.signal.aborted)setSnapshot({owner:request,slots:[],error:e.message})})
  return ()=>controller.abort()
 },[doctorId,date,request,valid])
 const current=snapshot?.owner===request?snapshot:null
 const error=!valid?'Ngày khám không còn trong phạm vi cho phép. Hãy chọn ngày khác.':current?.error||''
 const slots=valid?(current?.slots||[]):[]
 return {key,date,slots,error,loading:valid&&!current,today,now,availableSlots:slots.filter(s=>futureBookingSlot(s,date,now)),reload:()=>setRevision(v=>v+1)}
}
