import { useEffect, useState } from 'react'
import { useDebounce } from '../../hooks/useDebounce.js'
export default function CatalogSelect({ label, request, value, onChange, required = false, activeOnly = true }) {
  const [keyword, setKeyword] = useState(''), [page, setPage] = useState(1), [result, setResult] = useState(null), [error, setError] = useState('')
  const search = useDebounce(keyword)
  useEffect(() => {
    const c = new AbortController()
    request({ keyword: search, pageNumber: page, pageSize: 20, ...(activeOnly ? { isActive: true } : {}) }, c.signal).then(r => { if (!c.signal.aborted) { setResult(r); setError('') } })
      .catch(e => { if (!c.signal.aborted) setError(e.message) })
    return () => c.abort()
  }, [search, page, request, activeOnly])
  return <fieldset><legend>{label}</legend><label>Tìm {label.toLowerCase()}<input value={keyword} onChange={e => { setKeyword(e.target.value); setPage(1) }} /></label>
    <label>{label}<select required={required} value={value} onChange={e => onChange(e.target.value)}><option value="">Chọn {label.toLowerCase()}</option>
      {value && !result?.items.some(v => String(v.id ?? v.doctorId) === String(value)) && <option value={value}>Đã chọn #{value}</option>}
      {result?.items.map(v => <option key={v.id ?? v.doctorId} value={v.id ?? v.doctorId}>{v.fullName ?? v.name}</option>)}</select></label>
    {error && <p role="alert">{error}</p>}<button type="button" disabled={page === 1} onClick={() => setPage(p => p - 1)}>Trang trước</button><span> {page} </span><button type="button" disabled={!result?.hasNextPage} onClick={() => setPage(p => p + 1)}>Trang sau</button>
  </fieldset>
}
