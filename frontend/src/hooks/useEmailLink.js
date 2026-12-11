import { useEffect, useState } from 'react'
import { useSearchParams } from 'react-router-dom'
export function useEmailLink() {
  const [params, setParams] = useSearchParams()
  const [link] = useState(() => ({ token: params.get('token') || '', email: params.get('email') || '', userId: Number(params.get('userId')) }))
  useEffect(() => { if (params.has('token')) setParams({}, { replace: true }) }, [params, setParams])
  return link
}
