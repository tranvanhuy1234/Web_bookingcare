import { useEffect, useState } from 'react'
import { useDebounce } from './useDebounce.js'
import { auditLogService } from '../services/auditLogService.js'
export const initialAuditFilters = { keyword: '', userId: '', action: '', entityName: '', entityId: '', fromDate: '', toDate: '', isSuccess: '', correlationId: '', sortDirection: 'desc', pageNumber: 1, pageSize: 20 }
export function useAuditLogs() {
  const [filters, setFilters] = useState(initialAuditFilters), [result, setResult] = useState(null), [loading, setLoading] = useState(true), [error, setError] = useState(''), [revision, setRevision] = useState(0)
  const keyword = useDebounce(filters.keyword), query = JSON.stringify({ ...filters, keyword })
  useEffect(() => {
    const c = new AbortController(); let alive = true
    queueMicrotask(() => { if (alive) { setLoading(true); setError('') } })
    auditLogService.getAuditLogs(JSON.parse(query), c.signal).then(data => { if (alive) setResult(data) }).catch(e => { if (alive && e.name !== 'AbortError') { setError(e.message); setResult(null) } }).finally(() => { if (alive) setLoading(false) })
    return () => { alive = false; c.abort() }
  }, [query, revision])
  const setFilter = (key, value) => setFilters(old => ({ ...old, [key]: value, pageNumber: key === 'pageNumber' ? value : 1 }))
  return { filters, result, loading, error, setFilter, resetFilters: () => setFilters(initialAuditFilters), refresh: () => setRevision(v => v + 1), correlate: id => setFilters({ ...initialAuditFilters, correlationId: id }) }
}
