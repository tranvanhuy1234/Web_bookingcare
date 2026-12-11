import { useEffect } from 'react'
import { connectChat } from '../services/chatSignalRService.js'
export function useChatConnection(active, identity, handlers, connectionRef) {
  useEffect(() => {
    if (!active) return
    const client = connectChat({ identity, ...handlers }); connectionRef.current = client
    return () => { connectionRef.current = null; client.stop().catch(() => {}) }
  }, [active, identity, handlers, connectionRef])
}
