import { authReturnUrl } from '../utils/authReturnUrl.js'
import { Navigate, Outlet, useLocation } from 'react-router-dom'
import { useAuth } from '../hooks/useAuth.js'
import { roleHome } from '../constants/roles.js'
import Loading from '../components/common/Loading.jsx'
export default function PublicRoute() {
  const auth = useAuth(), location = useLocation()
  if (auth.isLoading) return <Loading />
  return auth.isAuthenticated ? <Navigate to={authReturnUrl(location.state?.returnTo) || roleHome(auth.roles)} replace /> : <Outlet />
}
