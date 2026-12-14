import Icon from '../../components/ui/Icon.jsx'
import { useEffect, useState } from 'react'
import { useParams } from 'react-router-dom'
import { useChat } from '../../hooks/useChat.js'
import ConversationList from '../../components/chat/ConversationList.jsx'
import ChatHeader from '../../components/chat/ChatHeader.jsx'
import ChatInfoPanel from '../../components/chat/ChatInfoPanel.jsx'
import MessageList from '../../components/chat/MessageList.jsx'
import MessageComposer from '../../components/chat/MessageComposer.jsx'
import TypingIndicator from '../../components/chat/TypingIndicator.jsx'
function ChatWindow() {
  const c = useChat(), [reply, setReply] = useState(null), [info, setInfo] = useState(false)
  useEffect(() => { if (reply && c.messages.find(m => m.id === reply.id)?.isDeleted) queueMicrotask(() => setReply(null)) }, [c.messages, reply])
  return <><section className="chat-window"><ChatHeader onInfo={() => setInfo(v => !v)} />{c.error && <p role="alert">{c.error}</p>}<MessageList onReply={setReply} /><TypingIndicator users={c.typing} /><MessageComposer reply={c.messages.find(m => m.id === reply?.id) || reply} onCancelReply={() => setReply(null)} /></section>{info && <ChatInfoPanel />}</>
}
export default function ChatPage() {
  const c = useChat(), { conversationId } = useParams(), { openConversation } = c
  useEffect(() => { openConversation(conversationId || null); return () => openConversation(null) }, [conversationId, openConversation])
  return <main className={'chat-layout ' + (conversationId ? 'conversation-open' : '')}><ConversationList />{conversationId ? c.detail ? <ChatWindow key={conversationId} /> : <section className="chat-empty"><p role={c.error ? 'alert' : 'status'}>{c.error || 'Đang tải cuộc trò chuyện…'}</p><button onClick={c.sync}>Thử lại</button></section> : <section className="chat-empty"><Icon name="chat" size={56} /><h2>Trao đổi về lịch khám</h2><p>Chọn cuộc trò chuyện hoặc mở Chat từ chi tiết lịch hẹn.</p></section>}</main>
}
