import { Link } from 'react-router-dom'
import Icon from '../ui/Icon.jsx'
import SectionHeading from '../ui/SectionHeading.jsx'
const steps = [
  ['search','Tìm bác sĩ','Xem hồ sơ và lựa chọn chuyên khoa phù hợp.'],
  ['calendar','Chọn ngày & giờ','Tìm khung giờ đang còn trống trong lịch khám.'],
  ['file','Kiểm tra thông tin','Hoàn thiện hồ sơ và xác nhận thông tin lịch hẹn.'],
  ['check','Theo dõi lịch hẹn','Xem trạng thái xác nhận và đến khám theo lịch.'],
]
export default function BookingGuide({ detailed = false }) {
  return <section className="bc-booking-guide" id="quy-trinh"><SectionHeading eyebrow="ĐƠN GIẢN, TỪNG BƯỚC" title="Đặt lịch khám như thế nào?" description="Từ tìm kiếm đến theo dõi lịch hẹn, ngay trên BookingCare." to={detailed ? '/doctors' : '/huong-dan'} linkLabel={detailed ? 'Bắt đầu tìm bác sĩ' : 'Xem hướng dẫn'} />
    <ol className="bc-guide-grid">{steps.map(([icon,title,text],i) => <li key={title}><div className="bc-guide-symbol"><Icon name={icon} size={27} /><span>0{i+1}</span></div><h3>{title}</h3><p>{text}</p></li>)}</ol>
    {detailed && <p className="bc-guide-note"><Icon name="info" size={19} />Chọn giờ chưa giữ chỗ. Hệ thống sẽ kiểm tra lại khi bạn xác nhận đặt lịch. <Link to="/patient/appointments">Xem lịch khám của tôi</Link></p>}
  </section>
}
