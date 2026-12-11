import { useReviewList, useRatingSummary } from '../../hooks/useReviewQueries.js'
import ReviewFilters from './ReviewFilters.jsx'
import ReviewList from './ReviewList.jsx'
import ReviewTable from './ReviewTable.jsx'
import RatingSummary from './RatingSummary.jsx'
import Pagination from '../common/Pagination.jsx'
function DoctorSummary() {
  const s = useRatingSummary()
  return s.loading ? <p role="status">Đang tải tổng hợp đánh giá…</p> : s.error ? <p role="alert">{s.error.message}</p> : <RatingSummary summary={s.data} />
}
export default function ReviewListPage({ role }) {
  const s = useReviewList(role)
  return <main><h1>{role === 'patient' ? 'Đánh giá của tôi' : role === 'doctor' ? 'Đánh giá dành cho tôi' : 'Kiểm duyệt đánh giá'}</h1>
    {role === 'doctor' && <DoctorSummary />}<ReviewFilters state={s} role={role} /><button onClick={s.reload}>Tải lại danh sách</button>
    {s.loading ? <p role="status">Đang tải đánh giá…</p> : s.error ? <p role="alert">{s.error}</p> : !s.result?.items.length ? <p>Chưa có đánh giá phù hợp.</p> : role === 'admin' ? <ReviewTable items={s.result.items} /> : <ReviewList items={s.result.items} role={role} />}
    <Pagination result={s.result} disabled={s.loading} onChange={v => s.change('pageNumber', v)} itemLabel="đánh giá" />
  </main>
}
