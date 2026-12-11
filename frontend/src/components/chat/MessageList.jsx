import { useEffect } from 'react'
import { useChat } from '../../hooks/useChat.js'
import { useMessageScroll } from '../../hooks/useMessageScroll.js'
import { compareMessageId } from '../../utils/messageUtils.js'
import MessageBubble from './MessageBubble.jsx'
const clinicDay = value => new Date(value.endsWith('Z') ? value : value + 'Z').toLocaleDateString('vi-VN', { timeZone: 'Asia/Ho_Chi_Minh' })
export default function MessageList({ onReply }) {
  const c = useChat(), { messages, markAsRead } = c, scroll = useMessageScroll(c.messages)
  useEffect(() => {
    const root = scroll.scrollRef.current
    if (!root || typeof IntersectionObserver === 'undefined') return
    const visible = new Set()
    const observer = new IntersectionObserver(entries => {
      for (const e of entries) { const id = e.target.dataset.messageId; if (e.isIntersecting && e.intersectionRatio >= 0.8) visible.add(id); else visible.delete(id) }
      if (document.visibilityState === 'visible' && document.hasFocus() && visible.size) markAsRead([...visible].sort(compareMessageId).at(-1))
    }, { root, threshold: 0.8 })
    root.querySelectorAll('[data-message-id]').forEach(node => observer.observe(node))
    return () => observer.disconnect()
  }, [messages, markAsRead, scroll.scrollRef])
  return <><div className="chat-history-controls">{c.hasMore && <button disabled={c.loading} onClick={() => { scroll.beforeOlder(); c.loadOlderMessages() }}>Tải tin nhắn cũ hơn</button>}{scroll.hasNew && <button onClick={scroll.jumpToLatest}>Tin nhắn mới ↓</button>}</div>
    <div className="message-list" ref={scroll.scrollRef} onScroll={scroll.onScroll} role="log" aria-label="Lịch sử tin nhắn">
      {!c.messages.length && <p>Chưa có tin nhắn.</p>}
      {c.messages.map((m, i) => <div key={m.senderId + ':' + m.clientMessageId}>{(!i || clinicDay(m.createdAt) !== clinicDay(c.messages[i - 1].createdAt)) && <p className="chat-date">{clinicDay(m.createdAt)}</p>}<MessageBubble message={m} onReply={onReply} /></div>)}
    </div></>
}
