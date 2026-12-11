export default function MessageActions({ message, canSend, age, onRetry, onReply, onEdit, onDelete }) {
  return <div className="message-actions">{message.localStatus === 'Failed' ? <button onClick={onRetry}>Thử gửi lại</button> : !message.localStatus && <>
    {canSend && <button onClick={onReply}>Trả lời</button>}
    {message.canEdit && age <= 15 * 60000 && <button onClick={onEdit}>Sửa</button>}
    {message.canDelete && age <= 15 * 60000 && <button onClick={onDelete}>Thu hồi</button>}
  </>}</div>
}
