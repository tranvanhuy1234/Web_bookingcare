import { Navigate, Outlet, useLocation } from 'react-router-dom'
import { useAuth } from '../hooks/useAuth.js'
import Loading from '../components/common/Loading.jsx'
export default function ProtectedRoute() {
  const auth = useAuth(), location = useLocation()
  if (auth.isLoading) return <Loading />
  if (auth.restoreError && !auth.isAuthenticated) return <main><h1>Chưa thể khôi phục phiên</h1><p role="alert">{auth.restoreError}</p><button onClick={() => window.location.reload()}>Thử lại</button></main>
  return auth.isAuthenticated ? <Outlet /> : <Navigate to="/login" replace state={{ returnTo: location.pathname + location.search }} />
}
