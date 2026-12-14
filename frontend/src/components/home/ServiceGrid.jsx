import { Link } from 'react-router-dom'
import { useAuth } from '../../hooks/useAuth.js'
import { roleHome } from '../../constants/roles.js'
import Icon from '../ui/Icon.jsx'
export default function ServiceGrid() {
  const auth = useAuth(), base = auth.isAuthenticated ? roleHome(auth.roles) : '/patient'
  const services = [
    ['doctor','/doctors','Đặt khám theo bác sĩ','Tìm người đồng hành phù hợp'],
    ['grid','/specialties','Khám theo chuyên khoa','Khám phá chuyên khoa'],
    ['calendar',base+'/appointments','Quản lý lịch khám','Theo dõi lịch hẹn của bạn'],
    ['user','/account/profile','Hồ sơ cá nhân','Thông tin đầy đủ, thuận tiện'],
    ['bell','/notifications','Thông báo lịch hẹn','Cập nhật ngay trên nền tảng'],
    ...(auth.isAuthenticated && !auth.roles.some(r=>['Doctor','Patient'].includes(r)) ? [['file','/admin/audit-logs','Nhật ký hoạt động','Truy vết các thao tác quản trị']] : [['chat','/chat','Trao đổi theo lịch hẹn','Kết nối với người cùng lịch khám']]),
  ]
  return <section className="bc-services" aria-label="Dịch vụ BookingCare">{services.map(([icon,to,title,text]) => <Link className="bc-service-card" to={to} key={title}><span className="bc-service-icon"><Icon name={icon} size={28} /></span><h2>{title}</h2><p>{text}</p><Icon name="chevron" size={16} className="bc-service-arrow" /></Link>)}</section>
}
