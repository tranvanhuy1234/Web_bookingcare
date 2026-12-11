import { useEffect, useRef, useState } from 'react'
import { doctorService } from '../services/doctorService.js'
import { patientService } from '../services/patientService.js'
import { appointmentService } from '../services/appointmentService.js'
import { useAvailableSlots } from './useAvailableSlots.js'
import { clinicToday, addDays, isDateKey } from '../utils/dateUtils.js'
export function missingPatientFields(p) {
  if (!p) return ['Hồ sơ bệnh nhân']
  const fields = []
  if (!p.fullName?.trim() || p.fullName.trim().length > 100) fields.push('Họ tên')
  if (!/^\+?[0-9]{9,15}$/.test(p.phoneNumber || '')) fields.push('Số điện thoại')
  if (!p.dateOfBirth || p.dateOfBirth > clinicToday()) fields.push('Ngày sinh')
  if (p.gender == null || ![0, 1, 2].includes(p.gender)) fields.push('Giới tính')
  return fields
}
export function useBooking(doctorId, query, onCreated) {
  const [today] = useState(clinicToday)
  const selectedQueryDate = query.get('date')
  const initial = selectedQueryDate && isDateKey(selectedQueryDate) && selectedQueryDate >= today && selectedQueryDate <= addDays(today, 90) ? selectedQueryDate : today
  const [from, setFrom] = useState(initial), [doctor, setDoctor] = useState(null), [patient, setPatient] = useState(null), [loading, setLoading] = useState(true)
  const [specialtyId, setSpecialty] = useState(query.get('specialtyId') || ''), [slotId, setSlot] = useState(query.get('slotId') || ''), [reason, setReason] = useState('')
  const [step, setStep] = useState(0), [fee, setFee] = useState(null), [error, setError] = useState(''), [busy, setBusy] = useState(false), lock = useRef(false)
  const [version, setVersion] = useState(0)
  useEffect(() => {
    const c = new AbortController()
    queueMicrotask(() => { if (!c.signal.aborted) { setLoading(true); setError('') } })
    Promise.all([doctorService.detail(doctorId, c.signal), patientService.me(c.signal)]).then(([d, p]) => {
      if (c.signal.aborted) return
      setDoctor(d); setPatient(p); setFee(d.consultationFee)
      setSpecialty(old => d.specialties.some(s => String(s.id) === old) ? old : String(d.primarySpecialty?.id || d.specialties[0]?.id || ''))
    }).catch(e => { if (!c.signal.aborted) setError(e.message) }).finally(() => { if (!c.signal.aborted) setLoading(false) })
    return () => c.abort()
  }, [doctorId, version])
  const max = addDays(today, 90), to = addDays(from, 6) > max ? max : addDays(from, 6)
  const availability = useAvailableSlots(doctorId, from, to)
  const selected = availability.slots.find(s => String(s.timeSlotId) === String(slotId))
  const missing = missingPatientFields(patient)
  function next() {
    setError('')
    if (step === 0 && (!selected || !doctor?.specialties.some(s => String(s.id) === specialtyId))) { setError('Chọn chuyên khoa và khung giờ còn trống.'); return }
    if (step === 1 && missing.length) { setError('Vui lòng hoàn thiện: ' + missing.join(', ')); return }
    setStep(s => Math.min(2, s + 1))
  }
  async function submit(e) {
    e?.preventDefault()
    if (lock.current || step !== 2 || !selected || missing.length) return
    lock.current = true; setBusy(true); setError('')
    try {
      const result = await appointmentService.patient.create({ doctorId: Number(doctorId), specialtyId: Number(specialtyId), timeSlotId: selected.timeSlotId, reason, expectedConsultationFee: fee })
      onCreated(result)
    } catch (e) {
      const code = e.problem?.errorCode
      if (code === 'CONSULTATION_FEE_CHANGED') { setFee(e.problem.currentConsultationFee); setError(e.message + ' Giá đã xác nhận: ' + Number(fee).toLocaleString('vi-VN') + ' đ. Giá mới: ' + Number(e.problem.currentConsultationFee).toLocaleString('vi-VN') + ' đ. Hãy xem lại và xác nhận bằng nút đặt lịch.'); setStep(2) }
      else if (code === 'PATIENT_PROFILE_INCOMPLETE') { setStep(1); setError(e.message) }
      else if (code === 'PATIENT_APPOINTMENT_OVERLAP') { setSlot(''); setStep(0); setError(e.message) }
      else if (code === 'TIME_SLOT_NOT_AVAILABLE') { setSlot(''); availability.reload(); setStep(0); setError(e.message) }
      else setError(e.status === 0 ? 'Chưa xác định kết quả đặt lịch. Hãy kiểm tra Lịch khám của tôi trước khi đặt lại.' : e.message)
    } finally { lock.current = false; setBusy(false) }
  }
  return { doctor, patient, loading, specialtyId, setSpecialty, slotId, setSlot, reason, setReason, step, setStep, fee, error, busy,
    availability, selected, missing, next, submit, from, setFrom: d => { setSlot(''); setFrom(d) }, selectDate: d => { setSlot(''); availability.selectDate(d) },
    today, max, reloadProfile: () => setVersion(v => v + 1) }
}
