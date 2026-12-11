export default function ReplyPreview({ reply, onCancel }) {
  if (!reply) return null
  return <blockquote className="chat-reply-preview"><strong>{reply.senderName}</strong><span>{reply.isDeleted ? 'Tin nhắn đã được thu hồi' : reply.messageType === 1 ? 'Hình ảnh' : reply.messageType === 2 ? 'Tài liệu' : reply.contentPreview || reply.content}</span>{onCancel && <button type="button" onClick={onCancel}>Hủy trả lời</button>}</blockquote>
}
