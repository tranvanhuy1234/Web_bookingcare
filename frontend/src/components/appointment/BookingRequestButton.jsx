import Icon from '../ui/Icon.jsx'

export const bookingRequestLabel = 'GỬI YÊU CẦU ĐẶT LỊCH KHÁM'

export default function BookingRequestButton({ busy = false, disabled = false, type = 'button', onClick }) {
  return <button className="bc-booking-request" type={type} disabled={disabled || busy} onClick={onClick} aria-busy={busy}>
    <Icon name={busy ? 'clock' : 'calendarCheck'} size={20} className={busy ? 'bc-booking-spinner' : ''} />
    <span>{busy ? 'Đang gửi yêu cầu...' : bookingRequestLabel}</span>
  </button>
}
