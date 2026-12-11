import { useEffect, useState } from 'react'
export default function TypingIndicator({ users }) {
  const [now, setNow] = useState(Date.now), expires = Object.values(users).filter(v => v > now)
  const nextExpiry = expires.length ? Math.min(...expires) : null
  useEffect(() => {
    if (!nextExpiry) return
    const timer = setTimeout(() => setNow(Date.now()), Math.max(1, nextExpiry - Date.now() + 20))
    return () => clearTimeout(timer)
  }, [nextExpiry])
  return expires.length ? <p role="status" className="chat-typing">Người trò chuyện đang nhập…</p> : null
}
