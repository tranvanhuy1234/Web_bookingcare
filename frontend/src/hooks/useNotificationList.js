import { useEffect } from 'react'
import { useProfileList } from './useProfileQueries.js'
import { useNotifications } from './useNotifications.js'
import { notificationService } from '../services/notificationService.js'
export function useNotificationList() {
  const context = useNotifications()
  const list = useProfileList(notificationService.list, { pageSize: 20 })
  const { reload } = list
  useEffect(() => { if (context.revision > 0) reload() }, [context.revision, reload])
  return list
}
