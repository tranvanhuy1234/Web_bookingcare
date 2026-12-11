import { useSpecialties } from '../../hooks/useSpecialties.js'
import Pagination from '../common/Pagination.jsx'
export default function SpecialtyPicker({ selected, onChange, disabled = false }) {
  const state = useSpecialties()
  return <section><label>Tìm chuyên khoa để chọn<input value={state.query.keyword} onChange={e => state.change('keyword', e.target.value)} disabled={disabled} /></label>
    {state.loading ? <p>Đang tải chuyên khoa…</p> : state.error ? <p role="alert">{state.error}</p> : state.result?.items.map(s => <label className="check-row" key={s.id}><input type="checkbox" disabled={disabled} checked={selected.some(x => x.id === s.id)} onChange={e => onChange(e.target.checked ? [...selected, s] : selected.filter(x => x.id !== s.id))} />{s.name}</label>)}
    <Pagination itemLabel="chuyên khoa" result={state.result} disabled={state.loading || disabled} onChange={v => state.change('pageNumber', v)} />
    <p>Đã chọn: {selected.map(s => s.name).join(', ') || 'Chưa chọn'}</p></section>
}

