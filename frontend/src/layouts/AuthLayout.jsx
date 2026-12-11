import { Outlet } from 'react-router-dom'
export default function AuthLayout() {
  return <section className="auth-shell"><aside><p className="eyebrow">CHÀO MỪNG ĐẾN BOOKINGCARE</p><h1>Chăm sóc sức khỏe,<br />bắt đầu từ kết nối.</h1><p>Một tài khoản để quản lý thông tin và chuẩn bị cho hành trình chăm sóc sức khỏe của bạn.</p><span className="health-art" aria-hidden="true">+</span></aside><main className="auth-card"><Outlet /></main></section>
}
