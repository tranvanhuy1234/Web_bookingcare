export default function MessageStatus({ status, own, read }) {
  return <p className="message-status">{status === 'Sending' ? 'Đang gửi' : status === 'Failed' ? 'Gửi thất bại hoặc chưa xác định' : own ? read ? 'Đã đọc' : 'Đã gửi' : ''}</p>
}
