import { useEffect, useRef } from 'react'
import { Link,useNavigate,useSearchParams } from 'react-router-dom'
import { useBooking } from '../../hooks/useBooking.js'
import BookingStepper from './BookingStepper.jsx'
import BookingSummary from './BookingSummary.jsx'
import BookingSchedulePicker from './BookingSchedulePicker.jsx'
import SpecialtySelector from './SpecialtySelector.jsx'
import PatientInformation from './PatientInformation.jsx'
import Icon from '../ui/Icon.jsx'
import BookingRequestButton from './BookingRequestButton.jsx'
export { default as PatientInformation } from './PatientInformation.jsx'
export default function BookingForm({doctorId}){return <BookingSession key={String(doctorId)} doctorId={doctorId}/>}
function BookingSession({doctorId}){
 const [query]=useSearchParams(),navigate=useNavigate()
 const returnTo='/booking/'+doctorId+(query.toString()?'?'+query.toString():'')
 const s=useBooking(doctorId,query,a=>navigate('/booking/success/'+a.id,{replace:true,state:{createdId:a.id,createdAt:Date.now()}}))
 const stepContent=useRef(null),previousStep=useRef(s.step)
 useEffect(()=>{
  if(previousStep.current!==s.step){
   stepContent.current?.scrollIntoView?.({block:'start',behavior:'instant'})
   stepContent.current?.focus({preventScroll:true})
   previousStep.current=s.step
  }
 },[s.step])
 if(s.loading)return <p role="status" className="loading">Đang tải thông tin đặt lịch…</p>
 if(!s.doctor||!s.patient)return <section className="bc-schedule-error"><Icon name="info" size={30}/><h1>Chưa thể mở trang đặt lịch</h1><p role="alert">{s.error||'Không thể tải thông tin đặt lịch.'}</p><Link to="/patient/profile" state={{returnTo}}>Hồ sơ bệnh nhân</Link><button type="button" onClick={s.reloadProfile}>Thử lại</button></section>
 const back=i=>{if(!s.busy&&i<s.step)s.setStep(i)}
 return <form className="booking-form bc-day-booking" onSubmit={s.submit}><div className="bc-booking-heading"><p className="eyebrow">CHỦ ĐỘNG CHĂM SÓC SỨC KHỎE</p><h1>Đặt lịch khám</h1><p>Chọn một ngày và giờ phù hợp. Kiểm tra thông tin trước khi xác nhận.</p></div><BookingStepper step={s.step} onBack={back} disabled={s.busy}/>
  <fieldset className="bc-booking-flow-layout" disabled={s.busy}><div ref={stepContent} tabIndex={-1} className="bc-booking-current-step">
   {s.error&&<div role="alert" className="alert error">{s.error}</div>}
   {s.error?.includes('Phiên đăng nhập')&&<Link to="/login" state={{returnTo}} target="_blank" rel="noreferrer">Đăng nhập lại ở tab mới</Link>}
   {s.step===0&&<><SpecialtySelector specialties={s.doctor.specialties} value={s.specialtyId} onChange={s.setSpecialty} disabled={s.busy}/><BookingSchedulePicker doctorId={doctorId} date={s.date} onDateChange={s.selectDate} today={s.today} max={s.max} specialtyId={s.specialtyId} availability={s.availability} selectedId={s.slotId} onSelect={s.setSlot} disabled={s.busy}/></>}
   {s.step===1&&<section aria-label="Thông tin bệnh nhân"><h2>Thông tin bệnh nhân</h2><p>Thông tin được lấy từ hồ sơ của bạn. Kiểm tra và cập nhật nếu cần.</p><PatientInformation patient={s.patient}/>{s.missing.length>0&&<p role="alert" className="alert error">Cần hoàn thiện: {s.missing.join(', ')}.</p>}<div className="bc-profile-edit-links"><Link to="/account/profile" state={{returnTo}} target="_blank" rel="noreferrer">Thông tin tài khoản</Link><Link to="/patient/profile" state={{returnTo}} target="_blank" rel="noreferrer">Hồ sơ bệnh nhân</Link><button type="button" className="secondary" onClick={s.reloadProfile}>Cập nhật từ hồ sơ</button></div><p className="hint">Liên kết mở ở tab mới để giữ lịch đã chọn. Sau khi lưu hồ sơ, quay lại và cập nhật thông tin tại đây.</p><label className="bc-booking-reason">Lý do khám<textarea maxLength={1000} value={s.reason} onChange={e=>s.setReason(e.target.value)} placeholder="Mô tả ngắn lý do bạn muốn thăm khám"/></label><small>{s.reason.length}/1000 ký tự</small></section>}
   {s.step===2&&<section aria-label="Xác nhận thông tin" className="bc-booking-confirmation"><h2>Kiểm tra thông tin</h2><p>Vui lòng kiểm tra lịch khám ở phần tóm tắt và thông tin người bệnh dưới đây.</p><PatientInformation patient={s.patient}/><div className="bc-confirm-reason"><h3>Lý do khám</h3><p>{s.reason||'Không có'}</p></div><p className="bc-confirm-note"><Icon name="info" size={19}/>Sau khi tạo thành công, lịch hẹn ở trạng thái Chờ xác nhận. Đây chưa phải xác nhận khám từ bác sĩ.</p><p className="hint">Bạn chỉ có thể hủy hoặc đổi lịch trước giờ bắt đầu ít nhất 2 giờ theo quy định hiện tại.</p></section>}
  </div><BookingSummary state={s}>{s.step>0&&<button type="button" className="secondary" onClick={()=>back(s.step-1)}>Quay lại</button>}{s.step<2?<button key="booking-next" type="button" onClick={s.next} disabled={!s.selected||s.uncertain||s.completed||s.step===1&&s.missing.length>0}>Tiếp tục<Icon name="arrow" size={17}/></button>:<BookingRequestButton type="submit" busy={s.busy} disabled={!s.selected||s.missing.length>0||s.uncertain||s.completed}/>}{s.step===0&&!s.selected&&<p className="hint">Vui lòng chọn ngày và khung giờ khám để tiếp tục.</p>}<Link to="/patient/appointments" className="bc-check-appointments">Kiểm tra Lịch khám của tôi</Link></BookingSummary></fieldset>
 </form>
}
