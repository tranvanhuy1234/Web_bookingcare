import { useEffect, useState } from 'react'
import { AuthContext } from './authContextValue.js'
import { authRuntime } from '../services/authRuntime.js'
import { authService } from '../services/authService.js'

export function AuthProvider({ children }) {
  const [session, setSession] = useState(authRuntime.session)
  const [isLoading, setLoading] = useState(!authRuntime.session)
  const [restoreError, setRestoreError] = useState('')
  useEffect(() => {
    let active = true
    const unsubscribe = authRuntime.subscribe(value => { if (active) setSession(value) })
    authService.refresh().catch(error => {
      if (active && error.status !== 401) setRestoreError(error.message)
    }).finally(() => { if (active) setLoading(false) })
    return () => { active = false; unsubscribe() }
  }, [])
  const value = {
    user: session?.user ?? null, accessToken: session?.accessToken ?? null,
    roles: session?.user?.roles ?? [], isAuthenticated: Boolean(session), isLoading, restoreError,
    hasRole: role => session?.user?.roles?.includes(role) ?? false,
    login: authService.login, logout: authService.logout, logoutAll: authService.logoutAll,
    refreshAccessToken: authService.refresh, restoreSession: authService.refresh, getCurrentUser: authService.getCurrentUser,
  }
  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>
}
