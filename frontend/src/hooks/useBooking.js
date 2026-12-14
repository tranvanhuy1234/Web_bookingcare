import { useEffect,useRef,useState } from 'react'
import { doctorService } from '../services/doctorService.js'
import { patientService } from '../services/patientService.js'
import { appointmentService } from '../services/appointmentService.js'
import { scheduleService } from '../services/scheduleService.js'
import { useDayAvailability } from './useDayAvailability.js'
import { clinicToday,addDays } from '../utils/dateUtils.js'
import { bookingDayAllowed,futureBookingSlot } from '../utils/bookingDateUtils.js'
import { validCreatedAppointment } from '../utils/bookingResponse.js'
export function missingPatientFields(p){
 if(!p)return ['Hồ sơ bệnh nhân']
 const fields=[]
 if(!p.fullName?.trim()||p.fullName.trim().length>100)fields.push('Họ tên')
 if(!/^\+?[0-9]{9,15}$/.test(p.phoneNumber||''))fields.push('Số điện thoại')
 if(!p.dateOfBirth||p.dateOfBirth>clinicToday())fields.push('Ngày sinh')
 if(p.gender==null||![0,1,2].includes(p.gender))fields.push('Giới tính')
 return fields
}
export function useBooking(doctorId,query,onCreated){
 const [entry]=useState(()=>{const today=clinicToday(),requested=query.get('date');const validDate=!requested||bookingDayAllowed(requested,today);return {date:validDate&&requested?requested:today,validDate,specialty:query.get('specialtyId')||'',slot:query.get('slotId')||''}})
 const [date,setDate]=useState(entry.date)
 const [specialtyId,setSpecialtyId]=useState(entry.specialty),[choice,setChoice]=useState(null),[reason,setReason]=useState('')
 const [step,setStep]=useState(0),[fee,setFee]=useState(null),[error,setError]=useState(''),[busy,setBusy]=useState(false),[uncertain,setUncertain]=useState(false),[completed,setCompleted]=useState(false)
 const [version,setVersion]=useState(0),[profile,setProfile]=useState(null)
 const terminal=useRef(false)
 const lock=useRef(false),active=useRef(false),preflight=useRef(null),linkConsumed=useRef(false)
 const profileKey=String(doctorId)+':'+version
 useEffect(()=>{active.current=true;return ()=>{active.current=false;preflight.current?.abort()}},[doctorId])
 useEffect(()=>{
  const c=new AbortController()
  Promise.all([doctorService.detail(doctorId,c.signal),patientService.me(c.signal)]).then(([doctor,patient])=>{
   if(c.signal.aborted)return
   setProfile({key:profileKey,doctor,patient});setFee(doctor.consultationFee)
   setSpecialtyId(old=>doctor.specialties.some(s=>String(s.id)===old)?old:String(doctor.primarySpecialty?.id||doctor.specialties[0]?.id||''))
   if(!linkConsumed.current){
    linkConsumed.current=true
    const validSpecialty=!entry.specialty||doctor.specialties.some(s=>String(s.id)===entry.specialty)
    const specialty=validSpecialty&&entry.specialty?entry.specialty:String(doctor.primarySpecialty?.id||doctor.specialties[0]?.id||'')
    if(entry.validDate&&validSpecialty&&entry.slot)setChoice({scope:JSON.stringify([String(doctorId),entry.date,specialty]),id:entry.slot})
   }
  }).catch(e=>{if(!c.signal.aborted)setProfile({key:profileKey,error:e.message})})
  return ()=>c.abort()
 },[doctorId,profileKey,entry])
 const data=profile?.key===profileKey?profile:null,doctor=data?.doctor,patient=data?.patient
 const availability=useDayAvailability(doctorId,date,specialtyId),today=availability.today,max=addDays(today,90)
 const scope=JSON.stringify([String(doctorId),date,specialtyId])
 const selected=doctor&&!availability.loading&&!availability.error&&choice?.scope===scope?availability.availableSlots.find(s=>String(s.timeSlotId)===choice.id):null
 const missing=missingPatientFields(patient),specialtyValid=doctor?.specialties.some(s=>String(s.id)===specialtyId)
 function selectDate(value){if(busy||!bookingDayAllowed(value,today,max)||value===date)return;setChoice(null);setDate(value);setError('')}
 function selectSpecialty(value){if(busy||value===specialtyId||!doctor?.specialties.some(s=>String(s.id)===value))return;setChoice(null);setSpecialtyId(value);setError('')}
 function selectSlot(id){if(!busy&&availability.availableSlots.some(s=>String(s.timeSlotId)===String(id))){setChoice({scope,id:String(id)});setError('')}}
 function next(){
  setError('')
  if(!selected||!specialtyValid){setStep(0);setError('Chọn chuyên khoa và khung giờ còn trống.');return}
  if(step===1&&missing.length){setError('Vui lòng hoàn thiện: '+missing.join(', '));return}
  if(step===1&&reason.length>1000){setError('Lý do khám tối đa 1000 ký tự.');return}
  setStep(s=>Math.min(2,s+1))
 }
 function reloadAvailability(){setChoice(null);availability.reload()}
 async function submit(e){
  e?.preventDefault()
  if(lock.current||terminal.current||uncertain||completed||step!==2||!selected||!specialtyValid||missing.length||reason.length>1000)return
  lock.current=true;setBusy(true);setError('');let sent=false
  const controller=new AbortController();preflight.current=controller
  try{
   const fresh=await scheduleService.availableSlots(doctorId,date,controller.signal)
   if(controller.signal.aborted||!active.current)return
   const stillAvailable=fresh.some(s=>String(s.timeSlotId)===String(selected.timeSlotId)&&s.startTime===selected.startTime&&s.endTime===selected.endTime&&futureBookingSlot(s,date))
   if(!stillAvailable){setChoice(null);availability.reload();setStep(0);setError('Khung giờ vừa không còn khả dụng. Vui lòng chọn lại; thông tin bệnh nhân và lý do khám vẫn được giữ.');return}
   sent=true
   const request={doctorId:Number(doctorId),specialtyId:Number(specialtyId),timeSlotId:selected.timeSlotId,reason,expectedConsultationFee:fee}
   const result=await appointmentService.patient.create(request)
   if(!active.current)return
   if(!validCreatedAppointment(result,request,date,selected)){terminal.current=true;setUncertain(true);setError('Chưa xác định kết quả đặt lịch: phản hồi máy chủ chưa đầy đủ hoặc không khớp lịch đã chọn. Hãy kiểm tra Lịch khám của tôi trước khi đặt lại.');return}
   terminal.current=true;setCompleted(true);setChoice(null);setReason('');availability.reload()
   onCreated(result)
  }catch(e){
   if(!active.current||controller.signal.aborted)return
   const code=e.problem?.errorCode
   if(!sent)setError('Không thể kiểm tra lại giờ khám. Chưa gửi yêu cầu đặt lịch. '+e.message)
   else if(code==='CONSULTATION_FEE_CHANGED'){setFee(e.problem.currentConsultationFee);setError(e.message+' Giá đã xác nhận: '+Number(fee).toLocaleString('vi-VN')+' đ. Giá mới: '+Number(e.problem.currentConsultationFee).toLocaleString('vi-VN')+' đ. Hãy xem lại và xác nhận bằng nút đặt lịch.');setStep(2)}
   else if(code==='PATIENT_PROFILE_INCOMPLETE'){setStep(1);setError(e.message)}
   else if(code==='PATIENT_APPOINTMENT_OVERLAP'){setChoice(null);setStep(0);setError(e.message)}
   else if(['TIME_SLOT_NOT_AVAILABLE','TIME_SLOT_NOT_FOUND','TIME_SLOT_EXPIRED','SCHEDULE_INACTIVE','DOCTOR_NOT_ELIGIBLE'].includes(code)){reloadAvailability();setStep(0);setError('Khung giờ hoặc lịch bác sĩ không còn khả dụng. Vui lòng chọn lại. '+e.message)}
   else if(e.status===401)setError('Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại trước khi gửi yêu cầu; thông tin đã nhập vẫn được giữ trong tab này.')
   else if(e.status===0||e.status>=500||e instanceof SyntaxError){terminal.current=true;setUncertain(true);setError('Chưa xác định kết quả đặt lịch. Hãy kiểm tra Lịch khám của tôi trước khi đặt lại. Không gửi lại yêu cầu trong lúc kết quả chưa rõ.')}
   else setError(e.message)
  }finally{lock.current=false;if(active.current)setBusy(false)}
 }
 return {doctor,patient,loading:!data,error:data?.error||error,specialtyId,setSpecialty:selectSpecialty,slotId:selected?String(selected.timeSlotId):'',setSlot:selectSlot,reason,setReason,step,setStep,fee,busy,uncertain,completed,
  availability:{...availability,reload:reloadAvailability},selected,missing,next,submit,date,selectDate,today,max,reloadProfile:()=>setVersion(v=>v+1)}
}
