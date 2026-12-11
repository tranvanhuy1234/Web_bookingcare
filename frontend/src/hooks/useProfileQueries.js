import { useCallback, useEffect, useState } from 'react'
import { useDebounce } from './useDebounce.js'
export function useProfileList(request, initial = {}) {
  const [query, setQuery] = useState({ keyword: '', pageNumber: 1, pageSize: 10, sortBy: 'Name', sortDirection: 'ASC', ...initial })
  const keyword = useDebounce(query.keyword)
  const [result, setResult] = useState(null), [loading, setLoading] = useState(true), [error, setError] = useState(''), [version, setVersion] = useState(0)
  const reload = useCallback(() => setVersion(v => v + 1), [])
  const serialized = JSON.stringify({ ...query, keyword })
  useEffect(() => {
    const c = new AbortController()
    queueMicrotask(() => { if (!c.signal.aborted) { setLoading(true); setError('') } })
    request(JSON.parse(serialized), c.signal).then(data => { if (!c.signal.aborted) setResult(data) })
      .catch(e => { if (!c.signal.aborted) setError(e.message) }).finally(() => { if (!c.signal.aborted) setLoading(false) })
    return () => c.abort()
  }, [serialized, version, request])
  return { query, result, loading, error, reload,
    change: (field, value) => setQuery(q => ({ ...q, [field]: value, ...(field === 'pageNumber' ? {} : { pageNumber: 1 }) })) }
}
export function useProfileDetail(request, id) {
  const [data, setData] = useState(null), [loading, setLoading] = useState(true), [error, setError] = useState(null), [version, setVersion] = useState(0)
  useEffect(() => {
    const c = new AbortController()
    queueMicrotask(() => { if (!c.signal.aborted) { setLoading(true); setError(null) } })
    request(id, c.signal).then(v => { if (!c.signal.aborted) setData(v) }).catch(e => { if (!c.signal.aborted) setError(e) }).finally(() => { if (!c.signal.aborted) setLoading(false) })
    return () => c.abort()
  }, [request, id, version])
  return { data, loading, error, reload: () => setVersion(v => v + 1) }
}

