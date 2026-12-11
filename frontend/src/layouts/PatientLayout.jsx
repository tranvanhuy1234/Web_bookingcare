import { Link, Outlet } from 'react-router-dom'
export default function PatientLayout() {
  return <div><nav className="account-nav"><Link to="/patient">Khu vực bệnh nhân</Link><Link to="/patient/appointments">Lịch khám</Link><Link to="/patient/profile">Hồ sơ bệnh nhân</Link><Link to="/patient/reviews">Đánh giá</Link><Link to="/chat">Tin nhắn</Link><Link to="/notifications">Thông báo</Link><Link to="/account/profile">Thông tin tài khoản</Link></nav><Outlet /></div>
}

