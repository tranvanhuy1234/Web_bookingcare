import { useEffect, useRef } from 'react'
export default function Modal({ title, children, onClose, busy = false }) {
  const ref = useRef(null)
  useEffect(() => { const dialog = ref.current; dialog.showModal(); return () => dialog.close() }, [])
  return <dialog ref={ref} className="modal" onCancel={e => { e.preventDefault(); if (!busy) onClose() }} aria-label={title}>
    <h2>{title}</h2>{children}<button disabled={busy} onClick={onClose}>Đóng</button>
  </dialog>
}

