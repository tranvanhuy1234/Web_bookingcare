import { Link } from 'react-router-dom'
import Icon from '../../components/ui/Icon.jsx'
export default function ForbiddenPage(){return <main className="bc-error-page"><span className="bc-error-symbol"><Icon name="shield" size={38}/></span><p className="eyebrow">PHÂN QUYỀN TÀI KHOẢN</p><h1>403 · Không đủ quyền truy cập</h1><p>Vai trò hiện tại không được phép vào khu vực này.</p><Link className="bc-button" to="/">Về trang chủ<Icon name="arrow" size={18}/></Link></main>}
