import { useMemo } from 'react'
import { appointmentService } from '../services/appointmentService.js'
import { useProfileList, useProfileDetail } from './useProfileQueries.js'
export const useAppointments = role => useProfileList(appointmentService[role].list, { sortBy: 'AppointmentDate', sortDirection: 'DESC', upcoming: '', history: '' })
export const useAppointmentDetail = (role, id) => useProfileDetail(appointmentService[role].detail, id)
export function useAppointmentHistory(role, id) {
  const request = useMemo(() => (q, signal) => appointmentService[role].history(id, q, signal), [role, id])
  return useProfileList(request)
}
