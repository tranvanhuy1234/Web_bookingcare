import { useState } from 'react'
import { NavLink, Outlet, useLocation } from 'react-router-dom'
import Drawer from '../components/ui/Drawer.jsx'
import Icon from '../components/ui/Icon.jsx'
export default function WorkspaceLayout({ title, links }) {
 const [open,setOpen]=useState(false), [collapsed,setCollapsed]=useState(false), location=useLocation()
 const current=[...links].sort((a,b)=>b[0].length-a[0].length).find(([path])=>location.pathname===path||location.pathname.startsWith(path+'/'))||[null,'Chi tiết']
 const menu=<nav aria-label={title}>{links.map(([to,label,icon])=><NavLink end={['/admin','/doctor','/patient'].includes(to)} key={to} to={to} title={label} onClick={()=>setOpen(false)}><Icon name={icon||'grid'} size={19}/><span>{label}</span></NavLink>)}</nav>
 return <div className={'bc-workspace'+(collapsed?' bc-workspace-collapsed':'')}><button className="bc-workspace-mobile secondary" onClick={()=>setOpen(true)}><Icon name="menu" size={18}/>Menu {title.toLowerCase()}</button><aside className="bc-sidebar"><div className="bc-sidebar-heading"><strong>{title}</strong><button className="bc-icon-button" aria-label={collapsed?'Mở rộng thanh bên':'Thu gọn thanh bên'} onClick={()=>setCollapsed(v=>!v)}><Icon name="menu" size={18}/></button></div>{menu}</aside><section className="bc-workspace-content"><p className="bc-breadcrumb">{title} / {current[1]}</p><Outlet/></section>{open&&<Drawer title={title} onClose={()=>setOpen(false)}>{menu}</Drawer>}</div>
}
