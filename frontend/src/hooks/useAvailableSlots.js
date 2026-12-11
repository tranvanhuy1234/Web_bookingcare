import { useEffect, useState } from 'react'
import { scheduleService } from '../services/scheduleService.js'
export function useAvailableSlots(doctorId, fromDate, toDate) {
  const [dates, setDates] = useState([]), [selectedDate, selectDate] = useState(''), [slots, setSlots] = useState([])
  const [loading, setLoading] = useState(true), [error, setError] = useState(''), [version, setVersion] = useState(0)
  useEffect(() => {
    const c = new AbortController()
    queueMicrotask(() => { if (!c.signal.aborted) { setLoading(true); setError(''); setSlots([]) } })
    scheduleService.availableDates(doctorId, { fromDate, toDate }, c.signal).then(rows => {
      if (c.signal.aborted) return
      setDates(rows); selectDate(old => rows.some(d => d.workDate === old) ? old : rows[0]?.workDate || '')
    }).catch(e => { if (!c.signal.aborted) { setError(e.message); setDates([]); selectDate('') } })
      .finally(() => { if (!c.signal.aborted) setLoading(false) })
    return () => c.abort()
  }, [doctorId, fromDate, toDate, version])
  const [slotsLoading, setSlotsLoading] = useState(false), [slotsError, setSlotsError] = useState('')
  useEffect(() => {
    const c = new AbortController()
    queueMicrotask(() => { if (!c.signal.aborted) { setSlots([]); setSlotsError(''); setSlotsLoading(Boolean(selectedDate)) } })
    if (selectedDate) scheduleService.availableSlots(doctorId, selectedDate, c.signal).then(data => { if (!c.signal.aborted) setSlots(data) })
      .catch(e => { if (!c.signal.aborted) setSlotsError(e.message) }).finally(() => { if (!c.signal.aborted) setSlotsLoading(false) })
    return () => c.abort()
  }, [doctorId, selectedDate, version])
  return { dates, selectedDate, selectDate, slots, loading, error, slotsLoading, slotsError, reload: () => setVersion(v => v + 1) }
}
