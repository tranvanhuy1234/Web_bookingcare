import { useEffect, useState } from 'react'
import { scheduleService } from '../services/scheduleService.js'
import { useProfileList, useProfileDetail } from './useProfileQueries.js'
import { clinicToday, calendarRange, moveCalendar } from '../utils/dateUtils.js'
export function useCalendar() {
  const [date, setDate] = useState(clinicToday), [view, setView] = useState('month')
  return { date, setDate, view, setView, range: calendarRange(date, view),
    move: direction => setDate(d => moveCalendar(d, view, direction)), today: () => setDate(clinicToday()) }
}
export function useSchedules(range) {
  const [state, setState] = useState({ data: [], loading: true, error: '' }), [version, setVersion] = useState(0)
  const key = JSON.stringify(range)
  useEffect(() => {
    const c = new AbortController()
    queueMicrotask(() => { if (!c.signal.aborted) setState(s => ({ ...s, loading: true, error: '' })) })
    ;(async () => {
      try {
        const data = []
        for (let page = 1; ; page++) {
          const result = await scheduleService.doctor.list({ ...JSON.parse(key), pageNumber: page, pageSize: 100 }, c.signal)
          if (c.signal.aborted) return
          data.push(...result.items)
          if (!result.hasNextPage) break
        }
        if (!c.signal.aborted) setState({ data, loading: false, error: '' })
      } catch (e) { if (!c.signal.aborted) setState({ data: [], loading: false, error: e.message }) }
    })()
    return () => c.abort()
  }, [key, version])
  return { ...state, reload: () => setVersion(v => v + 1) }
}
export const useAdminSchedules = () => useProfileList(scheduleService.admin.list, { keyword: '', sortBy: 'WorkDate', ...calendarRange(clinicToday(), 'month') })
export const useScheduleDetail = (admin, id) => useProfileDetail((admin ? scheduleService.admin : scheduleService.doctor).detail, id)
