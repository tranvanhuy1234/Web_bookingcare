import { useEffect, useState } from 'react'
import { dashboardService } from '../services/dashboardService.js'
export function useDashboard(role) {
  const [query, setQuery] = useState({}), [revision, setRevision] = useState(0)
  const [state, setState] = useState({ data: null, loading: true, error: '' })
  const serialized = JSON.stringify(query)
  useEffect(() => {
    let alive = true; const c = new AbortController()
    queueMicrotask(() => { if (alive) setState({ data: null, loading: true, error: '' }) })
    dashboardService.get(role, JSON.parse(serialized), c.signal).then(data => {
      if (alive) setState({ data, loading: false, error: '' })
    }).catch(e => { if (alive && e.name !== 'AbortError') setState({ data: null, loading: false, error: e.message }) })
    return () => { alive = false; c.abort() }
  }, [role, serialized, revision])
  return { ...state, query, apply: setQuery, refresh: () => setRevision(v => v + 1) }
}
