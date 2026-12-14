import Brand from '../components/ui/Brand.jsx'
import heroPhoto from '../assets/images/stock/bac-si-tu-van.jpg'
import StockImage from '../components/ui/StockImage.jsx'
import { Outlet } from 'react-router-dom'
export default function AuthLayout() {
  return <section className="auth-shell"><aside><div className="bc-auth-brand"><Brand /></div><p className="eyebrow">CHÀO MỪNG ĐẾN BOOKINGCARE</p><h1>Chăm sóc sức khỏe,<br />bắt đầu từ kết nối.</h1><p>Một tài khoản để quản lý thông tin và chuẩn bị cho hành trình chăm sóc sức khỏe của bạn.</p><StockImage className="bc-auth-image" src={heroPhoto} alt="Ảnh minh họa bác sĩ tư vấn cho người bệnh" width="1600" height="1067" loading="lazy" /><p className="hint">Ảnh minh họa, không phải buổi khám trên hệ thống.</p></aside><main className="auth-card"><Outlet /></main></section>
}
