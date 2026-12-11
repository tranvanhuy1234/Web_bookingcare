import { useEffect, useRef, useState } from 'react'
import { messageService } from '../../services/messageService.js'
export default function FileMessage({ message }) {
  const [busy, setBusy] = useState(false), [error, setError] = useState(''), controllerRef = useRef(null), aliveRef = useRef(false), urlRef = useRef(null)
  useEffect(() => { aliveRef.current = true; return () => { aliveRef.current = false; controllerRef.current?.abort(); if (urlRef.current) URL.revokeObjectURL(urlRef.current) } }, [])
  async function download() {
    if (busy) return; setBusy(true); setError(''); const controller = new AbortController(); controllerRef.current = controller
    try {
      const blob = await messageService.download(message.conversationId, message.id, controller.signal)
      if (controller.signal.aborted || !aliveRef.current) return
      const url = URL.createObjectURL(blob); urlRef.current = url
      const a = document.createElement('a'); a.href = url; a.download = message.attachment.fileName; a.click()
      URL.revokeObjectURL(url); urlRef.current = null
    } catch (e) { if (!controller.signal.aborted && aliveRef.current) setError(e.message) } finally { if (aliveRef.current) setBusy(false) }
  }
  return <div><p>{message.attachment.fileName} · {(message.attachment.fileSize / 1024).toFixed(1)} KB</p><button disabled={busy} onClick={download}>{busy ? 'Đang tải…' : 'Tải tài liệu'}</button>{error && <p role="alert">{error}</p>}</div>
}
