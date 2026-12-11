import { useEffect, useState } from 'react'
import { specialtyService } from '../services/specialtyService.js'
import { useDebounce } from './useDebounce.js'
function useSpecialtyList(admin, initial = {}) {
  const [query, setQuery] = useState({ keyword: '', sortBy: admin ? 'CreatedAt' : 'Name', sortDirection: admin ? 'DESC' : 'ASC', pageNumber: 1, pageSize: 10, ...(admin ? { isDeleted: false } : {}), ...initial })
  const keyword = useDebounce(query.keyword)
  const [result, setResult] = useState(null), [error, setError] = useState(''), [loading, setLoading] = useState(true), [version, setVersion] = useState(0)
  const serialized = JSON.stringify({ ...query, keyword })
  useEffect(() => {
    const controller = new AbortController()
    queueMicrotask(() => { if (!controller.signal.aborted) { setLoading(true); setError('') } })
    const request = admin ? specialtyService.getAdminSpecialties : specialtyService.getPublicSpecialties
    request(JSON.parse(serialized), controller.signal).then(data => { if (!controller.signal.aborted) setResult(data) })
      .catch(e => { if (!controller.signal.aborted) setError(e.message) }).finally(() => { if (!controller.signal.aborted) setLoading(false) })
    return () => controller.abort()
  }, [serialized, version, admin])
  return { query, result, error, loading,
    change: (field, value) => setQuery(old => ({ ...old, [field]: value, ...(field === 'pageNumber' ? {} : { pageNumber: 1 }) })),
    reload: () => setVersion(v => v + 1) }
}
export function useSpecialties(initial) { return useSpecialtyList(false, initial) }
export function useAdminSpecialties() { return useSpecialtyList(true) }

