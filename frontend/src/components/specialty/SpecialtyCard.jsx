import { Link } from 'react-router-dom'
import { useState } from 'react'
import { specialtyImageUrl } from '../../services/specialtyService.js'
export function SpecialtyImage({ specialty, className = '' }) {
  const [failed, setFailed] = useState(null)
  const url = specialtyImageUrl(specialty.imageUrl)
  return url && failed !== url ? <img className={'specialty-image ' + className} src={url} alt={specialty.name} onError={() => setFailed(url)} /> :
    <div className={'specialty-placeholder ' + className} aria-label="Chưa có hình ảnh"><span aria-hidden="true">✚</span></div>
}
export default function SpecialtyCard({ specialty }) {
  return <article className="specialty-card"><Link to={'/specialties/' + specialty.slug}><SpecialtyImage specialty={specialty} /><div className="specialty-card-body"><h2>{specialty.name}</h2><p>{specialty.doctorCount} bác sĩ đang hoạt động</p><span>Xem chuyên khoa →</span></div></Link></article>
}

