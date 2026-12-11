import { useCallback, useEffect, useState } from 'react'
import { userService } from '../services/userService.js'
import { authRuntime } from '../services/authRuntime.js'
export function syncProfile(profile) {
  const session = authRuntime.session
  if (session && session.user.id === profile.id) authRuntime.setSession({ ...session, user: { ...session.user, fullName: profile.fullName, phoneNumber: profile.phoneNumber, avatarUrl: profile.avatarUrl } })
}
export function useUserProfile() {
  const [profile, setProfile] = useState(null), [error, setError] = useState(''), [loading, setLoading] = useState(true)
  const apply = useCallback(value => { setProfile(value); syncProfile(value) }, [])
  useEffect(() => {
    const controller = new AbortController()
    userService.getCurrentProfile(controller.signal).then(v => { if (!controller.signal.aborted) apply(v) })
      .catch(e => { if (!controller.signal.aborted) setError(e.message) }).finally(() => { if (!controller.signal.aborted) setLoading(false) })
    return () => controller.abort()
  }, [apply])
  return { profile, error, loading, update: async body => apply(await userService.updateCurrentProfile(body)),
    upload: async file => { await userService.uploadAvatar(file); apply(await userService.getCurrentProfile()) },
    remove: async () => { await userService.removeAvatar(); apply(await userService.getCurrentProfile()) } }
}

