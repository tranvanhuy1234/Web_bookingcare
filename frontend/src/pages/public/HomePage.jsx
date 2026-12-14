import { Link } from 'react-router-dom'
import DoctorSection from '../../components/doctor/DoctorSection.jsx'
import SpecialtySection from '../../components/specialty/SpecialtySection.jsx'
import CareBanner from '../../components/home/CareBanner.jsx'
import HomeFaq from '../../components/home/HomeFaq.jsx'
import HomeSearch from '../../components/home/HomeSearch.jsx'
import ServiceGrid from '../../components/home/ServiceGrid.jsx'
import BookingGuide from '../../components/home/BookingGuide.jsx'
import Icon from '../../components/ui/Icon.jsx'
import heroPhoto from '../../assets/images/stock/doi-ngu-y-te.jpg'
import StockImage from '../../components/ui/StockImage.jsx'
export default function HomePage() {
  return <main className="bc-home"><section className="bc-hero"><div className="bc-container bc-hero-grid"><div className="bc-hero-copy"><p className="bc-eyebrow-pill"><span />NỀN TẢNG ĐẶT LỊCH KHÁM TRỰC TUYẾN</p><h1>Chăm sóc sức khỏe<br /><span>dễ dàng hơn mỗi ngày.</span></h1><p className="bc-hero-description">Tìm bác sĩ, lựa chọn chuyên khoa và đặt lịch khám phù hợp.<br className="bc-desktop-break" /> BookingCare đồng hành cùng bạn trên từng bước.</p><HomeSearch /><div className="bc-hero-actions"><Link className="bc-button" to="/doctors"><Icon name="calendar" size={18} />Đặt lịch khám ngay</Link><Link className="bc-inline-link" to="/huong-dan">Cách đặt lịch<Icon name="arrow" size={17} /></Link></div><div className="bc-hero-points"><span><Icon name="check" size={17} />Chủ động chọn giờ khám</span><span><Icon name="check" size={17} />Quản lý lịch hẹn thuận tiện</span></div></div>
      <figure className="bc-hero-visual"><StockImage src={heroPhoto} width="1600" height="1067" alt="Ảnh minh họa đội ngũ bác sĩ và điều dưỡng trong bệnh viện" fetchPriority="high" /><div className="bc-hero-feature"><span><Icon name="calendar" size={25} /></span><div>Lịch khám trong tầm tay<strong>Chọn thời gian phù hợp với bạn</strong></div></div><figcaption>Ảnh minh họa, không phải hồ sơ bác sĩ trên hệ thống.</figcaption></figure></div></section>
    <div className="bc-container"><ServiceGrid /><SpecialtySection /><CareBanner /><DoctorSection /><BookingGuide />
      <section className="bc-benefit-banner"><div><p className="eyebrow">MỘT NỀN TẢNG, NHIỀU TIỆN ÍCH</p><h2>Dành thời gian cho sức khỏe,<br />để BookingCare lo việc kết nối.</h2><p>Tiếp cận thông tin bác sĩ, theo dõi trạng thái lịch hẹn và quản lý hồ sơ của bạn ở cùng một nơi.</p><Link className="bc-button" to="/doctors">Tìm lịch khám phù hợp<Icon name="arrow" size={18} /></Link></div><ul>{[['clock','Chủ động thời gian','Xem ngày khám và khung giờ đang còn trống.'],['calendar','Theo dõi lịch hẹn','Xem chi tiết và cập nhật trạng thái lịch khám.'],['chat','Kết nối thuận tiện','Trao đổi trong cuộc trò chuyện gắn với lịch hẹn.']].map(([icon,title,desc]) => <li key={title}><span><Icon name={icon} size={26} /></span><div><h3>{title}</h3><p>{desc}</p></div></li>)}</ul></section>
      <HomeFaq />
    </div>
  </main>
}
