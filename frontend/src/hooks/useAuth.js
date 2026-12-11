import { useContext } from 'react'
import { AuthContext } from '../context/authContextValue.js'
export function useAuth() {
  const context = useContext(AuthContext)
  if (!context) throw new Error('useAuth cần AuthProvider.')
  return context
}
