import Icon from '../ui/Icon.jsx'
import { Link } from 'react-router-dom'
import { useState } from 'react'
import { specialtyImageUrl } from '../../services/specialtyService.js'
import { specialtyIllustration } from '../../utils/specialtyIllustrations.js'
export function SpecialtyImage({specialty,className=''}){
 const [failed,setFailed]=useState([]),actual=specialtyImageUrl(specialty.imageUrl),illustration=specialtyIllustration(specialty.slug)
 const src=actual&&!failed.includes(actual)?actual:illustration&&!failed.includes(illustration)?illustration:null
 if(!src)return <div className={'specialty-placeholder '+className} aria-label="Chưa có hình ảnh"><Icon name="heart" size={42}/></div>
 const image=<img className={'specialty-image '+className} src={src} width="640" height="400" loading="lazy" alt={src===actual?specialty.name:specialty.name+' — ảnh minh họa'} onError={()=>setFailed(old=>[...old,src])}/>
 return src===actual?image:<div className="specialty-illustration-wrap" aria-label="Ảnh minh họa chuyên khoa">{image}<span className="specialty-illustration-label">Ảnh minh họa</span></div>
}
export default function SpecialtyCard({specialty}){
 return <article className="specialty-card"><Link to={'/specialties/'+specialty.slug}><SpecialtyImage specialty={specialty}/><div className="specialty-card-body"><h2>{specialty.name}</h2><p>{specialty.doctorCount} bác sĩ đang hoạt động</p><span>Xem chuyên khoa <Icon name="arrow" size={16}/></span></div></Link></article>
}
