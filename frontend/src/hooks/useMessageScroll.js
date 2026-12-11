import { useLayoutEffect, useRef, useState } from 'react'
export function useMessageScroll(messages) {
  const scrollRef = useRef(null), nearRef = useRef(true), lastRef = useRef(null), anchorRef = useRef(null)
  const [hasNew, setNew] = useState(false)
  const last = messages.at(-1)?.id
  useLayoutEffect(() => {
    const node = scrollRef.current
    if (!node) return
    if (anchorRef.current) { node.scrollTop = anchorRef.current.top + node.scrollHeight - anchorRef.current.height; anchorRef.current = null }
    else if (nearRef.current || !lastRef.current) node.scrollTop = node.scrollHeight
    else if (lastRef.current !== last) queueMicrotask(() => setNew(true))
    lastRef.current = last
  }, [last, messages.length])
  function onScroll() {
    const n = scrollRef.current; if (!n) return
    nearRef.current = n.scrollHeight - n.scrollTop - n.clientHeight < 100
    if (nearRef.current) setNew(false)
  }
  function beforeOlder() { const n = scrollRef.current; if (n) anchorRef.current = { height: n.scrollHeight, top: n.scrollTop } }
  function jumpToLatest() { const n = scrollRef.current; if (n) { n.scrollTop = n.scrollHeight; nearRef.current = true; setNew(false) } }
  return { scrollRef, onScroll, hasNew, beforeOlder, jumpToLatest }
}
