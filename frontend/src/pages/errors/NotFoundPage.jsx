import { Link } from 'react-router-dom'
import Icon from '../../components/ui/Icon.jsx'
export default function NotFoundPage(){return <main className="bc-error-page"><span className="bc-error-symbol"><Icon name="search" size={38}/></span><p className="eyebrow">LỖI 404</p><h1>Không tìm thấy trang</h1><p>Đường dẫn có thể đã thay đổi hoặc không còn tồn tại. Hãy trở về trang chủ để tiếp tục tìm bác sĩ và chuyên khoa.</p><Link className="bc-button" to="/">Về trang chủ<Icon name="arrow" size={18}/></Link></main>}
