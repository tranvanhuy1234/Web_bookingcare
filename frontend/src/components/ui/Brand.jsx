import { Link } from 'react-router-dom'
import Icon from './Icon.jsx'
export default function Brand({ light = false }) {
  return <Link className={'bc-brand' + (light ? ' bc-brand-light' : '')} to="/" aria-label="BookingCare - Trang chủ"><span className="bc-brand-mark"><Icon name="heart" size={25} /><i /></span><span>Booking<span>Care</span><small>KẾT NỐI CHĂM SÓC SỨC KHỎE</small></span></Link>
}
