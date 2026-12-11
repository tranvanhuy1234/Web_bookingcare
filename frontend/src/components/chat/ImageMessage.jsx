import { useEffect, useState } from 'react'
import { messageService } from '../../services/messageService.js'
import { useChat } from '../../hooks/useChat.js'
export default function ImageMessage({ message }) {
  const c = useChat(), [url, setUrl] = useState(null), [error, setError] = useState(''), selected = c.previewMessageId === message.id
  useEffect(() => {
    if (!selected || message.isDeleted) return
    const controller = new AbortController(); let objectUrl = null
    messageService.download(message.conversationId, message.id, controller.signal).then(blob => {
      if (!controller.signal.aborted) { objectUrl = URL.createObjectURL(blob); setUrl(objectUrl) }
    }).catch(e => { if (!controller.signal.aborted) setError(e.message) })
    return () => { controller.abort(); if (objectUrl) URL.revokeObjectURL(objectUrl) }
  }, [selected, message.id, message.conversationId, message.isDeleted])
  return <div>{selected && url && !message.isDeleted ? <img className="chat-image" src={url} alt="Ảnh đính kèm trong cuộc trò chuyện" /> : <p>Hình ảnh riêng tư</p>}
    <button onClick={() => { setUrl(null); setError(''); c.setPreviewMessageId(selected ? null : message.id) }}>{selected ? 'Đóng ảnh' : 'Xem ảnh'}</button>{error && <p role="alert">{error}</p>}</div>
}
