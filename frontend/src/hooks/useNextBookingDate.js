import { useEffect,useRef,useState } from 'react'
import { scheduleService } from '../services/scheduleService.js'
import { addDays,isDateKey } from '../utils/dateUtils.js'
export function useNextBookingDate(doctorId,date,max,specialtyId=''){
 const key=JSON.stringify([doctorId,date,max,specialtyId]),request=useRef(null),[result,setResult]=useState(null)
 useEffect(()=>()=>request.current?.abort(),[key])
 async function search(){
  request.current?.abort();const controller=new AbortController();request.current=controller
  setResult({key,loading:true})
  try{
   let from=addDays(date,1),next=null
   while(from<=max&&!controller.signal.aborted){
    const end=addDays(from,30),to=end>max?max:end
    const rows=await scheduleService.availableDates(doctorId,{fromDate:from,toDate:to},controller.signal)
    if(controller.signal.aborted)return
    next=rows.filter(r=>isDateKey(r.workDate)&&r.workDate>=from&&r.workDate<=to&&r.availableSlotCount>0).sort((a,b)=>a.workDate.localeCompare(b.workDate))[0]?.workDate||null
    if(next)break
    from=addDays(to,1)
   }
   if(!controller.signal.aborted)setResult({key,date:next,loading:false})
  }catch(e){if(!controller.signal.aborted)setResult({key,error:e.message,loading:false})}
 }
 return {search,...(result?.key===key?result:{loading:false})}
}
