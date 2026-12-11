import { useState } from 'react'
import Modal from '../common/Modal.jsx'
import ReviewForm from './ReviewForm.jsx'
import { reviewService } from '../../services/reviewService.js'
export default function CreateReviewModal({ appointmentId, appointment, onClose, onSaved, onConflict, hiddenRestore }) {
  const [busy, setBusy] = useState(false)
  return <Modal title="Đánh giá bác sĩ" busy={busy} onClose={onClose}><p>Lịch khám đã hoàn thành: {appointment?.appointmentCode || '#' + appointmentId}{appointment?.workDate ? ' · ' + appointment.workDate : ''}</p>{hiddenRestore && <p>Đánh giá từng bị ẩn sẽ giữ trạng thái ẩn khi đánh giá lại, cần quản trị viên xem xét.</p>}
    <ReviewForm doctorName={appointment?.doctorName} specialtyName={appointment?.specialtyName} onBusy={setBusy} onConflict={onConflict}
      onSubmit={async values => { const r = await reviewService.patient.create({ appointmentId: Number(appointmentId), ...values }); onSaved(r) }} />
  </Modal>
}
