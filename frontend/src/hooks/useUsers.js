import { useEffect, useState } from 'react'
import { userService } from '../services/userService.js'
import { useDebounce } from './useDebounce.js'
export function useUsers() {
  const [query, setQuery] = useState({ keyword: '', pageNumber: 1, pageSize: 10, sortBy: 'CreatedAt', sortDirection: 'DESC', isDeleted: false })
  const keyword = useDebounce(query.keyword)
  const [result, setResult] = useState(null), [error, setError] = useState(''), [loading, setLoading] = useState(true), [version, setVersion] = useState(0)
  const serialized = JSON.stringify({ ...query, keyword })
  useEffect(() => {
    const controller = new AbortController()
    queueMicrotask(() => { if (!controller.signal.aborted) { setLoading(true); setError('') } })
    userService.getUsers(JSON.parse(serialized), controller.signal).then(value => { if (!controller.signal.aborted) setResult(value) })
      .catch(e => { if (!controller.signal.aborted) setError(e.message) }).finally(() => { if (!controller.signal.aborted) setLoading(false) })
    return () => controller.abort()
  }, [serialized, version])
  return { query, result, error, loading, change: (field, value) => setQuery(old => ({ ...old, [field]: value, ...(field === 'pageNumber' ? {} : { pageNumber: 1 }) })), reload: () => setVersion(v => v + 1) }
}

