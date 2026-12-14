import { useState } from 'react'
import { useNavigate } from 'react-router-dom'
import Icon from '../ui/Icon.jsx'
export default function HomeSearch() {
  const [kind, setKind] = useState('doctors'), [keyword, setKeyword] = useState(''), navigate = useNavigate()
  function search(e) { e.preventDefault(); navigate('/' + kind + (keyword.trim() ? '?' + new URLSearchParams({ keyword: keyword.trim() }) : '')) }
  return <div className="bc-search-card"><div className="bc-search-tabs" role="group" aria-label="Loại tìm kiếm"><button type="button" aria-pressed={kind === 'doctors'} onClick={() => setKind('doctors')}><Icon name="doctor" size={18} />Bác sĩ</button><button type="button" aria-pressed={kind === 'specialties'} onClick={() => setKind('specialties')}><Icon name="grid" size={18} />Chuyên khoa</button></div>
    <form className="bc-home-search" onSubmit={search}><Icon name="search" /><label className="sr-only" htmlFor="home-search">Tìm {kind === 'doctors' ? 'bác sĩ' : 'chuyên khoa'}</label><input id="home-search" value={keyword} onChange={e => setKeyword(e.target.value)} maxLength={100} placeholder={kind === 'doctors' ? 'Nhập tên bác sĩ bạn muốn tìm…' : 'Bạn đang tìm chuyên khoa nào?'} /><button type="submit">Tìm kiếm<Icon name="arrow" size={18} /></button></form>
  </div>
}
