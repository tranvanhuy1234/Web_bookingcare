import { useEffect, useRef, useState } from 'react'
import { Link, useNavigate, useParams } from 'react-router-dom'
import { useReviewDetail } from '../../hooks/useReviewQueries.js'
import { reviewService } from '../../services/reviewService.js'
import { reviewStatuses } from '../../constants/reviewStatus.js'
import ReviewCard from './ReviewCard.jsx'
import ReviewStatusBadge from './ReviewStatusBadge.jsx'
import EditReviewModal from './EditReviewModal.jsx'
import ReviewModerationModal from './ReviewModerationModal.jsx'
import ReplyForm from './ReplyForm.jsx'
import ConfirmDialog from '../common/ConfirmDialog.jsx'
import { clinicTimestamp } from '../../constants/appointmentStatus.js'
export default function ReviewDetailPage({ role }) {
  const { id } = useParams(), state = useReviewDetail(role, id), navigate = useNavigate()
  const [modal, setModal] = useState(''), [notice, setNotice] = useState(''), [error, setError] = useState(''), [busy, setBusy] = useState(false)
  const alive = useRef(false), lock = useRef(false)
  useEffect(() => { alive.current = true; return () => { alive.current = false } }, [])
  function saved() { if (!alive.current) return; setModal(''); setNotice('Đã lưu. Dữ liệu được tải lại từ máy chủ.'); state.reload() }
  function conflict() { if (!alive.current) return; setModal(''); setNotice('Đánh giá đã thay đổi. Hãy xem lại nội dung mới trước khi gửi quyết định.'); state.reload() }
  async function remove() {
    if (lock.current) return
    lock.current = true; setBusy(true); setError('')
    try {
      const r = role === 'admin' ? state.data.review : state.data
      if (role === 'patient') { await reviewService.patient.remove(r.id, r.expectedVersion); if (alive.current) navigate('/patient/reviews') }
      else { await reviewService.doctor.removeReply(r.id, r.expectedVersion); saved() }
    } catch (e) { if (alive.current) { setError(e.message); if (e.status === 409) conflict() } }
    finally { lock.current = false; if (alive.current) setBusy(false) }
  }
  if (state.loading) return <main><p role="status">Đang tải đánh giá…</p></main>
  if (state.error) return <main><p role="alert">{state.error.status === 404 ? 'Đánh giá không còn truy cập được hoặc không thuộc phạm vi của bạn.' : state.error.message}</p><Link to={'/' + role + '/reviews'}>Quay lại danh sách đánh giá</Link></main>
  const raw = state.data, r = role === 'admin' ? raw.review : raw
  const actions = r.moderationStatus === reviewStatuses.Pending ? ['approve', 'reject'] : r.moderationStatus === reviewStatuses.Published ? ['hide'] : r.moderationStatus === reviewStatuses.Hidden ? ['publish'] : []
  const actionLabels = { approve: 'Phê duyệt', reject: 'Từ chối', hide: 'Ẩn đánh giá', publish: 'Công bố lại' }
  return <main><Link to={'/' + role + '/reviews'}>← Danh sách đánh giá</Link><h1>Chi tiết đánh giá</h1>{notice && <p role="status">{notice}</p>}{error && <p role="alert">{error}</p>}
    <ReviewCard review={r} role={role} />
    {role !== 'doctor' && <><ReviewStatusBadge status={r.moderationStatus} isDeleted={r.isDeleted} /><p>Lý do kiểm duyệt: {r.moderationReason || 'Không có'}</p><p>Kiểm duyệt: {clinicTimestamp(r.moderatedAt)} · Cập nhật: {clinicTimestamp(r.updatedAt)}</p>
      <Link to={'/' + role + '/appointments/' + r.appointmentId}>Xem lịch hẹn {r.appointmentCode}</Link></>}
    {role === 'admin' && <p>Bệnh nhân: {raw.patientName} · Mã hồ sơ: {raw.patientId} · Người kiểm duyệt: {raw.moderatedByUserId ?? 'Chưa có'}</p>}
    <div className="calendar-toolbar"><button onClick={state.reload}>Tải lại</button>
      {role === 'patient' && <>{r.canEdit && <button onClick={() => setModal('edit')}>{r.moderationStatus === reviewStatuses.Rejected ? 'Sửa và gửi lại' : 'Chỉnh sửa đánh giá'}</button>}{r.canDelete && <button onClick={() => setModal('delete')}>Xóa đánh giá</button>}{r.canRestore && <Link to={'/patient/appointments/' + r.appointmentId}>Đánh giá lại từ lịch khám</Link>}</>}
      {role === 'doctor' && r.canReply && <><button onClick={() => setModal('reply')}>{r.doctorReply ? 'Chỉnh sửa phản hồi' : 'Tạo phản hồi'}</button>{r.doctorReply && <button onClick={() => setModal('delete')}>Xóa phản hồi</button>}</>}
      {role === 'admin' && raw.canModerate && actions.map(action => <button key={action} onClick={() => setModal(action)}>{actionLabels[action]}</button>)}
    </div>
    {modal === 'edit' && <EditReviewModal review={r} onClose={() => setModal('')} onSaved={saved} onConflict={conflict} />}
    {modal === 'delete' && <ConfirmDialog title={role === 'patient' ? 'Xóa mềm đánh giá' : 'Xóa phản hồi'} busy={busy} error={error} onClose={() => setModal('')} onConfirm={remove}>{role === 'patient' ? 'Đánh giá bị xóa sẽ không còn công khai; dữ liệu lịch khám vẫn được giữ nguyên.' : 'Chỉ phản hồi bị xóa, đánh giá và điểm số được giữ nguyên.'}</ConfirmDialog>}
    {modal === 'reply' && <ReplyForm key={r.expectedVersion} initial={r.doctorReply || ''} onCancel={() => setModal('')} onSubmit={async reply => {
      try { await reviewService.doctor[r.doctorReply ? 'updateReply' : 'createReply'](r.id, { reply, expectedVersion: r.expectedVersion }); saved() }
      catch (e) { if ([404, 409].includes(e.status)) conflict(); throw e }
    }} />}
    {role === 'admin' && actions.includes(modal) && <ReviewModerationModal review={r} action={modal} onClose={() => setModal('')} onSaved={saved} onConflict={conflict} />}
  </main>
}
