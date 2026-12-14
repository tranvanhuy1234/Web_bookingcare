import { useEffect, useRef } from 'react'
import Icon from './Icon.jsx'
export default function Drawer({ title, onClose, children }) {
  const ref = useRef(null)
  useEffect(() => { const d = ref.current; d.showModal(); return () => d.close() }, [])
  return <dialog ref={ref} className="bc-drawer" aria-label={title} onCancel={e => { e.preventDefault(); onClose() }} onClick={e => { if (e.target === e.currentTarget) onClose() }}>
    <div className="bc-drawer-heading"><h2>{title}</h2><button type="button" className="bc-icon-button" aria-label="Đóng menu" onClick={onClose}><Icon name="close" /></button></div>{children}
  </dialog>
}
