import { useEffect } from 'react'
import { connectNotifications } from '../services/signalRService.js'
export function useNotificationConnection(active, identity, onEvent, onState, onReconnect) {
  useEffect(() => {
    if (!active) return
    const client = connectNotifications({ identity, onEvent, onState, onReconnect })
    return () => { client.stop().catch(() => {}) }
  }, [active, identity, onEvent, onState, onReconnect])
}
