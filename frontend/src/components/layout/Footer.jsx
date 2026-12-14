import { Link } from 'react-router-dom'
import Brand from '../ui/Brand.jsx'
import Icon from '../ui/Icon.jsx'
const year = new Date().getFullYear()
export default function Footer() {
  return <footer className="bc-site-footer"><div className="bc-container bc-footer-grid"><div className="bc-footer-about"><Brand /><p>Kết nối thông tin bác sĩ và chuyên khoa.<br />Chủ động hơn trên hành trình chăm sóc sức khỏe của bạn.</p><span className="bc-footer-tag"><Icon name="calendar" size={17} />Đặt lịch khám trực tuyến</span></div>
    <div><h2>Khám phá BookingCare</h2><Link to="/doctors">Tìm bác sĩ</Link><Link to="/specialties">Tìm chuyên khoa</Link><Link to="/patient/appointments">Lịch khám của tôi</Link><Link to="/notifications">Thông báo lịch hẹn</Link></div>
    <div><h2>Hướng dẫn & hỗ trợ</h2><Link to="/huong-dan">Hướng dẫn đặt lịch</Link><Link to="/huong-dan#cau-hoi">Câu hỏi thường gặp</Link><Link to="/quyen-rieng-tu">Thông tin quyền riêng tư</Link><Link to="/dieu-khoan">Lưu ý sử dụng</Link></div>
    <div><h2>Tài khoản của bạn</h2><Link to="/login">Đăng nhập</Link><Link to="/register">Tạo tài khoản</Link><Link to="/account/profile">Thông tin cá nhân</Link><Link to="/account/sessions">Quản lý phiên đăng nhập</Link></div>
    </div><div className="bc-footer-bottom bc-container"><span>© {year} BookingCare. Kết nối chăm sóc sức khỏe.</span><span>Thông tin trên nền tảng không thay thế chẩn đoán và tư vấn trực tiếp.</span></div></footer>
}
