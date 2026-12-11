import { Link, Outlet, useLocation } from 'react-router-dom'
import { useState } from 'react'
export default function AdminLayout() {
  const [open, setOpen] = useState(false)
  const location = useLocation()
  return <div className="admin-layout"><button className="sidebar-toggle" onClick={() => setOpen(v => !v)} aria-expanded={open}>Menu quản trị</button>
    <aside className={open ? 'open' : ''}><Link className="brand" to="/admin">BookingCare</Link><nav aria-label="Quản trị"><Link to="/admin" onClick={() => setOpen(false)}>Tổng quan</Link><Link to="/admin/users" onClick={() => setOpen(false)}>Người dùng</Link><Link to="/admin/specialties" onClick={() => setOpen(false)}>Chuyên khoa</Link><Link to="/admin/doctors" onClick={() => setOpen(false)}>Bác sĩ</Link><Link to="/admin/appointments" onClick={() => setOpen(false)}>Lịch hẹn</Link><Link to="/admin/schedules" onClick={() => setOpen(false)}>Lịch làm việc</Link><Link to="/admin/patients" onClick={() => setOpen(false)}>Bệnh nhân</Link><Link to="/admin/reviews" onClick={() => setOpen(false)}>Đánh giá</Link><Link to="/admin/audit-logs" onClick={() => setOpen(false)}>Nhật ký hoạt động</Link><Link to="/notifications" onClick={() => setOpen(false)}>Thông báo</Link><Link to="/account/profile">Tài khoản của tôi</Link></nav></aside>
    <section className="admin-content"><p className="breadcrumb">Quản trị / {location.pathname === '/admin' ? 'Tổng quan' : location.pathname.includes('audit-logs') ? 'Nhật ký hoạt động' : location.pathname.includes('reviews') ? 'Đánh giá' : location.pathname.includes('appointments') ? 'Lịch hẹn' : location.pathname.includes('schedules') ? 'Lịch làm việc' : location.pathname.includes('specialties') ? 'Chuyên khoa' : location.pathname.includes('doctors') ? 'Bác sĩ' : location.pathname.includes('patients') ? 'Bệnh nhân' : 'Người dùng'}</p><Outlet /></section></div>
}

