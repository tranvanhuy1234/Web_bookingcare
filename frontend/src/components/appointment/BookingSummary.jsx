import Icon from '../ui/Icon.jsx'
import { DoctorAvatar } from '../doctor/DoctorCard.jsx'
import { dateLabel } from '../../utils/dateUtils.js'
import { currency } from '../../constants/appointmentStatus.js'
export default function BookingSummary({state:s,children}){
 const specialty=s.doctor.specialties.find(v=>String(v.id)===s.specialtyId)
 return <aside className="bc-booking-summary" aria-label="Tóm tắt lịch khám"><p className="eyebrow">LỊCH KHÁM CỦA BẠN</p><div className="bc-booking-summary-doctor"><DoctorAvatar doctor={s.doctor}/><div><h2>{s.doctor.fullName}</h2><p>{s.doctor.qualification||'Thông tin bằng cấp đang cập nhật'}</p></div></div><dl><div><dt><Icon name="doctor" size={16}/>Chuyên khoa</dt><dd>{specialty?.name||'Chưa chọn'}</dd></div><div><dt><Icon name="calendar" size={16}/>Ngày khám</dt><dd>{dateLabel(s.date)}</dd></div><div><dt><Icon name="clock" size={16}/>Giờ khám</dt><dd>{s.selected?s.selected.startTime.slice(0,5)+' – '+s.selected.endTime.slice(0,5):'Chưa chọn giờ khám'}</dd></div></dl><div className="bc-booking-price"><span>Giá khám</span><strong>{currency(s.fee)}</strong></div><p className="bc-booking-price-note">Mức phí được kiểm tra lại khi bạn xác nhận.</p><div className="bc-booking-summary-actions">{children}</div></aside>
}
