import { useEffect, useState } from 'react'
import { auditLogService } from '../services/auditLogService.js'
export function useAuditLogDetail(id) {
  const [state, setState] = useState({ id, loading: true, error: '', detail: null })
  useEffect(() => {
    const c = new AbortController(); let alive = true
    auditLogService.getAuditLogById(id, c.signal).then(detail => { if (alive) setState({ id, loading: false, error: '', detail }) }).catch(e => { if (alive && e.name !== 'AbortError') setState({ id, loading: false, error: e.message, detail: null }) })
    return () => { alive = false; c.abort() }
  }, [id])
  return state.id === id ? state : { id, loading: true, error: '', detail: null }
}
