import Icon from '../ui/Icon.jsx'
import { useContext } from 'react'
import { Link } from 'react-router-dom'
import { ChatContext } from '../../context/chatContextValue.js'
export default function ChatUnreadBadge() {
  const c = useContext(ChatContext)
  return c?.active ? <Link className="chat-unread-badge" to="/chat" aria-label={'Tin nhắn, ' + c.unreadCount + ' chưa đọc'}><Icon name="chat" size={20} /><span>Tin nhắn</span> {c.unreadCount > 0 && <b>{c.unreadCount > 99 ? '99+' : c.unreadCount}</b>}</Link> : null
}
