import { useEffect, useState } from 'react'
import { specialtyService } from '../services/specialtyService.js'
export function useSpecialtyDetail(key, admin = false) {
  const [data, setData] = useState(null), [error, setError] = useState(null), [loading, setLoading] = useState(true), [version, setVersion] = useState(0)
  useEffect(() => {
    const controller = new AbortController()
    queueMicrotask(() => { if (!controller.signal.aborted) { setLoading(true); setError(null) } })
    const request = admin ? specialtyService.getById : specialtyService.getBySlug
    request(key, controller.signal).then(value => { if (!controller.signal.aborted) setData(value) })
      .catch(e => { if (!controller.signal.aborted) setError(e) }).finally(() => { if (!controller.signal.aborted) setLoading(false) })
    return () => controller.abort()
  }, [key, admin, version])
  return { data, error, loading, reload: () => setVersion(v => v + 1) }
}

