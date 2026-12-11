import { useCallback, useEffect, useLayoutEffect, useMemo, useRef, useState } from 'react'
import { ChatContext } from './chatContextValue.js'
import { useAuth } from '../hooks/useAuth.js'
import { useChatConnection } from '../hooks/useChatConnection.js'
import { notificationIdentity } from '../services/signalRService.js'
import { conversationService } from '../services/conversationService.js'
import { messageService } from '../services/messageService.js'
import { compareMessageId, isMessageId, mergeMessages } from '../utils/messageUtils.js'
import { registerChatToastPolicy } from '../services/chatToastPolicy.js'
import { useDebounce } from '../hooks/useDebounce.js'
export function ChatProvider({ children }) {
  const auth = useAuth(), active = auth.isAuthenticated && !auth.isLoading && auth.roles.some(r => ['Patient', 'Doctor'].includes(r))
  const identity = active ? notificationIdentity({ user: auth.user, accessToken: auth.accessToken }) : ''
  return <ChatSession key={identity || 'guest'} active={active} identity={identity} user={auth.user}>{children}</ChatSession>
}
function ChatSession({ active, identity, user, children }) {
  const [conversations, setConversations] = useState(null), [query, setQuery] = useState({ keyword: '', isArchived: false, hasUnread: '', pageNumber: 1, pageSize: 20 })
  const keyword = useDebounce(query.keyword), serialized = JSON.stringify({ ...query, keyword })
  const [now, setNow] = useState(Date.now)
  useEffect(() => { if (!active) return; const timer = setInterval(() => setNow(Date.now()), 30000); return () => clearInterval(timer) }, [active])
  const [detail, setDetail] = useState(null), [messages, setMessages] = useState([]), [unreadCount, setUnread] = useState(0)
  const [loading, setLoading] = useState(false), [listLoading, setListLoading] = useState(false), [error, setError] = useState(''), [listError, setListError] = useState('')
  const [cursor, setCursor] = useState(null), [hasMore, setMore] = useState(false), [status, setStatus] = useState('disconnected')
  const [presence, setPresence] = useState(null), [typing, setTyping] = useState({}), [previewMessageId, setPreview] = useState(null)
  const aliveRef = useRef(false), epochRef = useRef(0), selectedRef = useRef(null), connRef = useRef(null), actionsRef = useRef({})
  const readsRef = useRef(new Set()), viewReadsRef = useRef(new Set()), messagesRef = useRef([]), queryRef = useRef(serialized), timerRef = useRef(null), oneRef = useRef(new Map()), refreshRef = useRef(null)
  const countGenerationRef = useRef(0), detailGenerationRef = useRef(0), lastTypingRef = useRef(0)
  const markRef = useRef(null), sendingRef = useRef(new Set()), typingRef = useRef(null)
  useEffect(() => { messagesRef.current = messages; queryRef.current = serialized }, [messages, serialized])
  const read = useCallback(async (fn, view = false) => {
    const c = new AbortController(), set = view ? viewReadsRef.current : readsRef.current; set.add(c)
    try { return await fn(c.signal) } finally { set.delete(c) }
  }, [])
  useEffect(() => registerChatToastPolicy(id => active && aliveRef.current && selectedRef.current === id && document.visibilityState === 'visible' && document.hasFocus()), [active])
  const valid = (id, epoch) => aliveRef.current && selectedRef.current === id && epochRef.current === epoch
  const refreshCount = useCallback(async () => {
    if (!active || !aliveRef.current) return
    const generation = ++countGenerationRef.current
    try { const result = await read(signal => conversationService.count(signal)); if (aliveRef.current && generation === countGenerationRef.current) setUnread(result.unreadCount) } catch { /* Keep last authoritative count until explicit reload. */ }
  }, [active, read])
  const loadConversations = useCallback(async () => {
    if (!active || !aliveRef.current) return
    refreshRef.current?.abort(); const c = new AbortController(); refreshRef.current = c
    setListLoading(true); setListError('')
    try { const result = await conversationService.list(JSON.parse(queryRef.current), c.signal); if (!c.signal.aborted && aliveRef.current) setConversations(result) }
    catch (e) { if (!c.signal.aborted && aliveRef.current) setListError(e.message) }
    finally { if (!c.signal.aborted && aliveRef.current) setListLoading(false) }
  }, [active])
  async function loadDetail(id, epoch) {
    const generation = ++detailGenerationRef.current
    try {
      const d = await read(signal => conversationService.detail(id, signal), true)
      if (valid(id, epoch) && generation === detailGenerationRef.current) setDetail(d)
      return d
    } catch (e) {
      if (valid(id, epoch) && [401, 403, 404].includes(e.status)) { setMessages([]); setDetail(null); setPreview(null) }
      throw e
    }
  }
  async function loadPresence(id, epoch) {
    try { const p = await read(signal => conversationService.presence(id, signal), true); if (valid(id, epoch)) setPresence(p) } catch { if (valid(id, epoch)) setPresence(null) }
  }
  async function loadOne(id, messageId, epoch) {
    if (!isMessageId(messageId)) return
    const version = (oneRef.current.get(messageId) || 0) + 1; oneRef.current.set(messageId, version); if (oneRef.current.size > 600) oneRef.current.delete(oneRef.current.keys().next().value)
    try {
      const m = await read(signal => messageService.detail(id, messageId, signal), true)
      if (valid(id, epoch) && oneRef.current.get(messageId) === version) setMessages(old => mergeMessages(old, [m]))
    } catch (e) { if (valid(id, epoch)) { setError(e.message); if ([403, 404].includes(e.status)) { setMessages([]); setDetail(null) } } }
  }
  async function sync() {
    const id = selectedRef.current, epoch = epochRef.current
    if (!id) return
    try {
      await connRef.current?.invoke('JoinConversation', id).catch(() => {})
      await loadDetail(id, epoch)
      const first = await read(signal => messageService.list(id, {}, signal), true)
      let rows = [...first.items], page = first, turns = 1
      const previous = messagesRef.current.filter(m => isMessageId(m.id)), minimum = previous[0]?.id
      // Re-fetch bounded visible pages to reconcile old edits/deletions, not only newly appended IDs.
      while (page.hasMore && page.nextCursor && turns < 10 && minimum && rows.length && compareMessageId(rows.at(-1).id, minimum) > 0) {
        page = await read(signal => messageService.list(id, { beforeId: page.nextCursor }, signal), true); rows.push(...page.items); turns++
      }
      if (!valid(id, epoch)) return
      const newest = first.items[0]?.id
      const refreshed = new Set(rows.map(m => m.id))
      setMessages(old => mergeMessages(old.filter(m => m.localStatus || m.isDeleted || refreshed.has(m.id) || newest && isMessageId(m.id) && compareMessageId(m.id, newest) > 0), rows))
      setCursor(page.nextCursor); setMore(page.hasMore)
      // Catch up after subscribe/fetch. At most 5 pages per sync; fresh window remains bounded.
      if (newest) {
        let after = newest
        for (let i = 0; i < 5; i++) {
          const extra = await read(signal => messageService.list(id, { afterId: after }, signal), true)
          if (!valid(id, epoch)) return
          setMessages(old => mergeMessages(old, extra.items))
          if (!extra.hasMore || !extra.nextCursor) break
          after = extra.nextCursor
        }
      }
      await loadPresence(id, epoch)
    } catch (e) { if (valid(id, epoch) && e.name !== 'AbortError') { setError(e.message); if ([403, 404].includes(e.status)) { setMessages([]); setDetail(null) } } }
  }
  const openConversation = useCallback(id => {
    const old = selectedRef.current; epochRef.current++; viewReadsRef.current.forEach(c => c.abort()); viewReadsRef.current.clear(); oneRef.current.clear(); markRef.current = null
    if (old) connRef.current?.invoke('LeaveConversation', old).catch(() => {})
    clearTimeout(typingRef.current); selectedRef.current = id; setDetail(null); setMessages([]); setPresence(null); setTyping({}); setPreview(null); setCursor(null); setMore(false); setError('')
    if (!id) { setLoading(false); return }
    if (!isMessageId(id)) { setError('Mã cuộc trò chuyện không hợp lệ.'); return }
    setLoading(true); const epoch = epochRef.current
    actionsRef.current.sync().finally(() => { if (valid(id, epoch)) setLoading(false) })
  }, [])
  const event = useCallback((name, payload) => {
    if (!aliveRef.current) return
    clearTimeout(timerRef.current); timerRef.current = setTimeout(() => { actionsRef.current.loadConversations(); actionsRef.current.refreshCount() }, 150)
    const id = selectedRef.current, epoch = epochRef.current
    if (!id || payload.conversationId !== id) return
    if (['MessageReceived', 'MessageUpdated', 'MessageDeleted'].includes(name)) actionsRef.current.loadOne(id, payload.messageId, epoch)
    if (['MessageRead', 'ConversationUpdated'].includes(name)) actionsRef.current.loadDetail(id, epoch).catch(e => { if (valid(id, epoch)) setError(e.message) })
    if (['UserOnline', 'UserOffline'].includes(name)) actionsRef.current.loadPresence(id, epoch)
    if (typeof payload.userId === 'number' && payload.userId !== user?.id && name === 'TypingStarted') setTyping(t => ({ ...t, [payload.userId]: Date.now() + 5000 }))
    if (name === 'TypingStopped') setTyping(t => { const next = { ...t }; delete next[payload.userId]; return next })
  }, [user?.id])
  const onState = useCallback(value => { if (aliveRef.current) { setStatus(value); if (value !== 'connected') { setPresence(null); setTyping({}) } } }, [])
  const onReconnect = useCallback(() => { if (aliveRef.current) { actionsRef.current.sync(); actionsRef.current.loadConversations(); actionsRef.current.refreshCount() } }, [])
  const handlers = useMemo(() => ({ onEvent: event, onState, onReconnect }), [event, onState, onReconnect])
  useLayoutEffect(() => { actionsRef.current = { sync, loadOne, loadDetail, loadPresence, loadConversations, refreshCount } })
  useEffect(() => {
    aliveRef.current = true; const reads = readsRef.current, viewReads = viewReadsRef.current
    const cancelAll = () => { epochRef.current++; refreshRef.current?.abort(); clearTimeout(timerRef.current); clearTimeout(typingRef.current) }
    const focus = () => { if (document.visibilityState === 'visible') { actionsRef.current.sync(); actionsRef.current.loadConversations(); actionsRef.current.refreshCount() } }
    document.addEventListener('visibilitychange', focus)
    return () => { aliveRef.current = false; cancelAll(); reads.forEach(c => c.abort()); viewReads.forEach(c => c.abort()); reads.clear(); viewReads.clear(); document.removeEventListener('visibilitychange', focus) }
  }, [])
  useEffect(() => { queryRef.current = serialized; if (active) queueMicrotask(() => { if (aliveRef.current) { loadConversations(); refreshCount() } }) }, [active, serialized, loadConversations, refreshCount])
  useChatConnection(active, identity, handlers, connRef)
  async function loadOlderMessages() {
    const id = selectedRef.current, epoch = epochRef.current
    if (!id || !cursor || loading) return
    setLoading(true)
    try { const p = await read(signal => messageService.list(id, { beforeId: cursor }, signal), true); if (valid(id, epoch)) { setMessages(old => { const merged = mergeMessages(p.items, old, 600), pending = merged.filter(m => m.localStatus); return [...merged.filter(m => !m.localStatus).slice(0, 300 - pending.length), ...pending] }); setCursor(p.nextCursor); setMore(p.hasMore) } }
    catch (e) { if (valid(id, epoch)) setError(e.message) } finally { if (valid(id, epoch)) setLoading(false) }
  }
  async function send(payload) {
    const id = selectedRef.current, epoch = epochRef.current
    if (!id || !detail?.canSend || sendingRef.current.has(payload.clientMessageId)) return
    if (messagesRef.current.filter(m => m.localStatus).length >= 5 && !messagesRef.current.some(m => m.clientMessageId === payload.clientMessageId)) throw new Error('Tối đa 5 tin đang chờ. Hãy xử lý các tin thất bại trước.')
    sendingRef.current.add(payload.clientMessageId)
    const optimistic = { id: 'local:' + payload.clientMessageId, conversationId: id, senderId: user.id, senderName: user.fullName, clientMessageId: payload.clientMessageId, messageType: payload.file ? /\.(jpg|jpeg|png|webp)$/i.test(payload.file.name) ? 1 : 2 : 0, content: payload.content, createdAt: new Date().toISOString(), localStatus: 'Sending', retryPayload: payload }
    setMessages(old => mergeMessages(old.filter(m => m.id !== optimistic.id), [optimistic]))
    try {
      const m = payload.file ? await read(signal => messageService.attachment(id, payload.clientMessageId, payload.file, payload.replyToMessageId, signal), true) : await read(signal => messageService.send(id, { clientMessageId: payload.clientMessageId, content: payload.content, replyToMessageId: payload.replyToMessageId }, signal), true)
      if (valid(id, epoch)) { setMessages(old => mergeMessages(old, [m])); await loadDetail(id, epoch); loadConversations(); refreshCount() }
    } catch (e) {
      if (valid(id, epoch)) { setMessages(old => old.map(m => m.id === optimistic.id ? { ...m, localStatus: 'Failed' } : m)); setError(e.message); if (e.status === 409) actionsRef.current.sync() }
    } finally { sendingRef.current.delete(payload.clientMessageId) }
  }
  async function mutateMessage(m, content, remove = false) {
    const id = selectedRef.current, epoch = epochRef.current
    try {
      if (remove) { await read(signal => messageService.remove(id, m.id, m.expectedVersion, signal), true); await loadOne(id, m.id, epoch) }
      else { const next = await read(signal => messageService.update(id, m.id, { content, expectedVersion: m.expectedVersion }, signal), true); if (valid(id, epoch)) setMessages(old => mergeMessages(old, [next])) }
      if (valid(id, epoch)) loadConversations()
    } catch (e) { if (valid(id, epoch)) { setError(e.message); if (e.status === 409) await loadOne(id, m.id, epoch) } throw e }
  }
  async function markAsRead(id) {
    const conversationId = selectedRef.current, epoch = epochRef.current
    if (!conversationId || !isMessageId(id) || markRef.current && compareMessageId(id, markRef.current) <= 0) return
    markRef.current = id
    try { await read(signal => messageService.read(conversationId, id, signal), true); if (valid(conversationId, epoch)) { await loadDetail(conversationId, epoch); refreshCount(); loadConversations() } }
    catch { if (valid(conversationId, epoch)) markRef.current = null }
  }
  async function preference(action) {
    const id = selectedRef.current, epoch = epochRef.current
    await read(signal => conversationService.preference(id, action, signal), true)
    if (valid(id, epoch)) { await loadDetail(id, epoch); loadConversations() }
  }
  function typingInput() {
    const id = selectedRef.current
    if (!id || !detail?.canSend || status !== 'connected') return
    if (Date.now() - lastTypingRef.current >= 1000) { lastTypingRef.current = Date.now(); connRef.current?.invoke('StartTyping', id).catch(() => {}) }
    clearTimeout(typingRef.current); typingRef.current = setTimeout(() => connRef.current?.invoke('StopTyping', id).catch(() => {}), 3000)
  }
  return <ChatContext.Provider value={{ active, now, userId: user?.id, conversations, query, changeQuery: (key, value) => setQuery(q => ({ ...q, [key]: value, ...(key === 'pageNumber' ? {} : { pageNumber: 1 }) })), loadConversations, listLoading, listError,
    detail, messages, unreadCount, status, loading, error, hasMore, nextCursor: cursor, presence, typing, previewMessageId, setPreviewMessageId: setPreview,
    openConversation, sync, sendMessage: send, retryMessage: m => send(m.retryPayload), updateMessage: (m, content) => mutateMessage(m, content), deleteMessage: m => mutateMessage(m, null, true), markAsRead, loadOlderMessages, preference, refreshUnreadCount: refreshCount, typingInput }}>
    {children}
  </ChatContext.Provider>
}
