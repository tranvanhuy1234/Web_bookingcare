import { useEffect } from 'react'
import Icon from '../ui/Icon.jsx'

// Transient feedback for a verified create response, never a persisted Notification.
export default function BookingSuccessToast({ onClose }) {
  useEffect(() => {
    const timer = setTimeout(onClose, 5000)
    return () => clearTimeout(timer)
  }, [onClose])
  return <section className="bc-booking-success-toast" role="status" aria-live="polite">
    <span className="bc-booking-toast-check"><Icon name="check" size={22} /></span>
    <div><strong>Đặt lịch khám thành công!</strong><p>Yêu cầu đặt lịch khám của bạn đã được gửi thành công.</p></div>
    <button type="button" className="bc-icon-button" aria-label="Đóng thông báo đặt lịch thành công" onClick={onClose}><Icon name="close" size={18} /></button>
  </section>
}
