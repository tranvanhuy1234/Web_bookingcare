import { isDateKey } from './dateUtils.js'

export function validCreatedAppointment(result, request, date, selected) {
  const time = /^(?:[01]\d|2[0-3]):[0-5]\d(?::[0-5]\d)?$/
  return Number.isInteger(result?.id) && result.id > 0 &&
    typeof result.appointmentCode === 'string' && !!result.appointmentCode.trim() &&
    result.doctorId === request.doctorId && result.specialtyId === request.specialtyId && result.timeSlotId === request.timeSlotId &&
    Number.isInteger(result.status) && result.status >= 0 && result.status <= 6 &&
    isDateKey(result.workDate) && result.workDate === date &&
    time.test(result.startTime) && time.test(result.endTime) && result.startTime < result.endTime &&
    result.startTime.slice(0, 5) === selected.startTime.slice(0, 5) && result.endTime.slice(0, 5) === selected.endTime.slice(0, 5) &&
    typeof result.consultationFee === 'number' && Number.isFinite(result.consultationFee) && result.consultationFee >= 0
}
