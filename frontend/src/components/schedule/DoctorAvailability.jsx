import { useState } from 'react'
import { useNavigate,useSearchParams } from 'react-router-dom'
import { useDayAvailability } from '../../hooks/useDayAvailability.js'
import { clinicToday,addDays,dateLabel } from '../../utils/dateUtils.js'
import { bookingDayAllowed } from '../../utils/bookingDateUtils.js'
import BookingSchedulePicker from '../appointment/BookingSchedulePicker.jsx'
import SpecialtySelector from '../appointment/SpecialtySelector.jsx'
import Icon from '../ui/Icon.jsx'
import BookingRequestButton from '../appointment/BookingRequestButton.jsx'
import { DoctorAvatar } from '../doctor/DoctorCard.jsx'
import { currency } from '../../constants/appointmentStatus.js'
export default function DoctorAvailability(props){return <AvailabilitySession key={String(props.doctorId)+':'+props.specialties?.map(s=>s.id).join(',')} {...props}/>}
function AvailabilitySession({doctorId,specialties=[],doctor}){
 const [query]=useSearchParams(),navigate=useNavigate(),[initialToday]=useState(clinicToday)
 const [date,setDate]=useState(()=>bookingDayAllowed(query.get('date'),initialToday)?query.get('date'):initialToday)
 const [specialty,setSpecialty]=useState(()=>String(specialties.find(s=>String(s.id)===query.get('specialtyId'))?.id||specialties.find(s=>s.isPrimary)?.id||specialties[0]?.id||''))
 const [choice,setChoice]=useState(null),availability=useDayAvailability(doctorId,date,specialty)
 const today=availability.today,max=addDays(today,90),scope=JSON.stringify([doctorId,date,specialty])
 const selected=!availability.loading&&!availability.error&&choice?.scope===scope?availability.availableSlots.find(t=>String(t.timeSlotId)===choice.id):null
 function changeDate(day){if(day!==date&&bookingDayAllowed(day,today,max)){setChoice(null);setDate(day)}}
 function changeSpecialty(id){if(id!==specialty&&specialties.some(s=>String(s.id)===id)){setChoice(null);setSpecialty(id)}}
 const reload=()=>{setChoice(null);availability.reload()}
 return <section className="doctor-availability bc-single-day-availability"><div className="bc-availability-heading"><span><Icon name="calendar" size={23}/></span><div><h2>Lịch khám</h2><p>Chọn ngày và giờ thuận tiện cho bạn.</p></div></div>
  <SpecialtySelector specialties={specialties} value={specialty} onChange={changeSpecialty}/>
  <BookingSchedulePicker doctorId={doctorId} date={date} onDateChange={changeDate} today={today} max={max} specialtyId={specialty} availability={{...availability,reload}} selectedId={selected?.timeSlotId} onSelect={id=>setChoice({scope,id})}/>
  <div className="bc-public-booking-selection" aria-label="Tóm tắt lựa chọn lịch khám">
   {doctor&&<div className="bc-public-selection-doctor"><DoctorAvatar doctor={doctor}/><div><strong>{doctor.fullName}</strong><span>{specialties.find(s=>String(s.id)===specialty)?.name||'Chưa chọn chuyên khoa'}</span></div></div>}
   <dl className="bc-public-selection-details"><div><dt>Ngày khám</dt><dd>{dateLabel(date)}</dd></div><div><dt>Giờ khám</dt><dd>{selected?selected.startTime.slice(0,5)+' – '+selected.endTime.slice(0,5):'Chưa chọn giờ khám'}</dd></div>{doctor?.consultationFee!=null&&<div><dt>Giá khám</dt><dd>{currency(doctor.consultationFee)}</dd></div>}</dl>
   <BookingRequestButton disabled={!selected||!specialty} onClick={()=>{if(selected&&specialty)navigate('/booking/'+doctorId+'?'+new URLSearchParams({specialtyId:specialty,slotId:String(selected.timeSlotId),date}))}}/>
   <p className="hint" aria-live="polite">{!selected?'Vui lòng chọn ngày và khung giờ khám để tiếp tục.':!specialty?'Bác sĩ chưa có chuyên khoa phù hợp để đặt lịch.':'Tiếp theo: kiểm tra hồ sơ và xác nhận thông tin trước khi gửi yêu cầu.'}</p>
  </div>
 </section>
}
