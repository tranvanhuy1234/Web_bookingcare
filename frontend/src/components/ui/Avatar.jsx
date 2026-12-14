import { useState } from 'react'
import { avatarUrl } from '../../services/userService.js'
import Icon from './Icon.jsx'
export default function Avatar({ name='', url, className='' }){
 const src=avatarUrl(url),[failed,setFailed]=useState(null)
 const initials=name.trim().split(/\s+/).filter(Boolean).slice(-2).map(v=>v[0]).join('').toUpperCase()
 return <span className={'bc-avatar '+className} role="img" aria-label={'Ảnh đại diện '+name}>{src&&src!==failed?<img src={src} alt="" loading="lazy" onError={()=>setFailed(src)}/>:initials||<Icon name="user" size={20}/>}</span>
}
