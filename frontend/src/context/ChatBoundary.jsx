import { lazy, Suspense } from 'react'
import { useAuth } from '../hooks/useAuth.js'
const ChatProvider = lazy(() => import('./ChatContext.jsx').then(module => ({ default: module.ChatProvider })))
export default function ChatBoundary({ children }) {
  const auth = useAuth()
  if (!auth.isAuthenticated || auth.isLoading || !auth.roles.some(role => ['Patient', 'Doctor'].includes(role))) return children
  return <Suspense fallback={<p role="status">Đang khởi tạo Chat…</p>}><ChatProvider>{children}</ChatProvider></Suspense>
}
