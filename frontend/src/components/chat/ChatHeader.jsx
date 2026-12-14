import Avatar from '../ui/Avatar.jsx'
import OnlineStatus from './OnlineStatus.jsx'
import { Link } from 'react-router-dom'
import { useChat } from '../../hooks/useChat.js'
export default function ChatHeader({ onInfo }) {
  const c = useChat(), other = c.detail.members.find(m => m.userId !== c.userId)
  const online = c.status === 'connected' && c.presence ? c.presence.find(p => p.userId === other.userId)?.isOnline : null
  return <header className="chat-header"><Link className="chat-back" to="/chat">← Danh sách</Link><Avatar name={other.name} url={other.avatarUrl} /><div><strong>{other.name}</strong><OnlineStatus online={online} /><small>{c.status === 'connected' ? 'Kết nối thời gian thực' : 'Đang dùng REST · ' + c.status}</small></div><button onClick={onInfo}>Thông tin</button><button onClick={c.sync}>Đồng bộ lại</button></header>
}
