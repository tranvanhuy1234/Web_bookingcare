import { useContext } from 'react'
import { ChatContext } from '../context/chatContextValue.js'
export function useChat() { const value = useContext(ChatContext); if (!value) throw new Error('ChatProvider is required'); return value }
