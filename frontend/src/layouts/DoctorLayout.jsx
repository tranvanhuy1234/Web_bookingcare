import { Link, Outlet } from 'react-router-dom'
export default function DoctorLayout() {
  return <div><nav className="account-nav"><Link to="/doctor">Khu vực bác sĩ</Link><Link to="/doctor/appointments">Lịch khám</Link><Link to="/doctor/schedules">Lịch làm việc</Link><Link to="/doctor/reviews">Đánh giá</Link><Link to="/doctor/profile">Hồ sơ bác sĩ</Link><Link to="/chat">Tin nhắn</Link><Link to="/notifications">Thông báo</Link><Link to="/account/profile">Thông tin tài khoản</Link></nav><Outlet /></div>
}
