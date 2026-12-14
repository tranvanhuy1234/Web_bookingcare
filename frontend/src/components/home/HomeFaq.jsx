import { Link } from 'react-router-dom'
import SectionHeading from '../ui/SectionHeading.jsx'
const questions=[
 ['Tôi bắt đầu đặt lịch như thế nào?',<>Tìm bác sĩ hoặc chuyên khoa, xem hồ sơ và chọn khung giờ đang còn trống. Đăng nhập tài khoản bệnh nhân để kiểm tra thông tin và xác nhận đặt lịch.</>],
 ['Chọn giờ khám đã giữ chỗ cho tôi chưa?',<>Chưa. Hệ thống kiểm tra lại khung giờ khi bạn xác nhận. Chỉ xem là đặt lịch thành công sau khi nhận được kết quả và mã lịch hẹn.</>],
 ['Tôi xem hoặc hủy lịch khám ở đâu?',<>Mở <Link to="/patient/appointments">Lịch khám của tôi</Link> để xem trạng thái. Những thao tác có thể thực hiện được hiển thị theo trạng thái và thời gian của từng lịch hẹn.</>],
 ['Tôi có thể trao đổi với bác sĩ không?',<>Tính năng trò chuyện gắn với lịch hẹn của bạn. Mở từ chi tiết lịch khám khi cuộc trò chuyện được phép sử dụng.</>],
]
export default function HomeFaq(){return <section className="bc-faq"><div><SectionHeading eyebrow="BẠN CẦN BIẾT" title="Đặt khám dễ dàng hơn" description="Giải đáp nhanh về cách sử dụng BookingCare."/><Link className="bc-inline-link" to="/huong-dan">Xem hướng dẫn đầy đủ →</Link></div><div>{questions.map(([title,body])=><details key={title}><summary>{title}<span aria-hidden="true">+</span></summary><p>{body}</p></details>)}</div></section>}
