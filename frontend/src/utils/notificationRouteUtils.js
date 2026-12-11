export function notificationRoute(notification, roles) {
  if (notification.referenceType === 'Conversation') {
    const id = notification.referenceId
    if (typeof id !== 'string' || !/^[1-9]\d{0,18}$/.test(id) || BigInt(id) > 9223372036854775807n || !roles.some(r => ['Patient', 'Doctor'].includes(r))) return null
    return '/chat/' + id
  }
  if (['Review.Patient', 'Review.Doctor', 'Review.Admin'].includes(notification.referenceType)) {
    const id = notification.referenceId, role = notification.referenceType.split('.')[1]
    if (typeof id !== 'string' || !/^[1-9]\d*$/.test(id) || !Number.isSafeInteger(Number(id)) || Number(id) > 2147483647 || !roles.includes(role)) return null
    return '/' + role.toLowerCase() + '/reviews/' + id
  }
  if (!Number.isSafeInteger(notification.appointmentId) || notification.appointmentId < 1) return null
  const type = notification.referenceType
  if (['Appointment.Patient', 'AppointmentNoShow.Patient'].includes(type) && roles.includes('Patient')) return '/patient/appointments/' + notification.appointmentId
  if (['Appointment.Doctor', 'AppointmentNoShow.Doctor'].includes(type) && roles.includes('Doctor')) return '/doctor/appointments/' + notification.appointmentId
  if (type === 'Appointment.Admin' && roles.includes('Admin')) return '/admin/appointments/' + notification.appointmentId
  return null
}
