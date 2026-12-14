import { Link } from 'react-router-dom'
import StockImage from '../ui/StockImage.jsx'
import Icon from '../ui/Icon.jsx'
import consultation from '../../assets/images/stock/healthcare-consultation.webp'
export default function CareBanner(){
 return <section className="bc-care-banner"><figure><StockImage src={consultation} width="1200" height="800" loading="lazy" alt="Ảnh minh họa bác sĩ thăm khám bằng ống nghe"/><figcaption>Hình ảnh minh họa chăm sóc y tế.</figcaption></figure><div><p className="eyebrow">BẮT ĐẦU TỪ SỰ CHỦ ĐỘNG</p><h2>Một lịch hẹn nhỏ.<br/>Một bước chăm sóc lớn.</h2><p>Tìm hiểu bác sĩ và chuyên khoa trước khi đặt khám. Lựa chọn ngày, giờ phù hợp để dành thời gian cho sức khỏe của bạn.</p><Link className="bc-button" to="/doctors">Khám phá đội ngũ bác sĩ<Icon name="arrow" size={18}/></Link></div></section>
}
