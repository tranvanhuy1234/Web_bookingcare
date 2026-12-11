import { usePublicReviews, useRatingSummary } from '../../hooks/useReviewQueries.js'
import ReviewFilters from './ReviewFilters.jsx'
import RatingSummary from './RatingSummary.jsx'
import ReviewList from './ReviewList.jsx'
import Pagination from '../common/Pagination.jsx'
export default function DoctorReviewsSection({ doctorId }) {
  const list = usePublicReviews(doctorId), summary = useRatingSummary(doctorId)
  return <section className="doctor-reviews-section"><h2>Đánh giá từ bệnh nhân</h2><p>Chỉ hiển thị đánh giá đã được kiểm duyệt. Ngày hiển thị là ngày tạo đánh giá.</p>
    {summary.loading ? <p role="status">Đang tải điểm đánh giá…</p> : summary.error ? <p role="alert">{summary.error.message}</p> : <RatingSummary summary={summary.data} />}
    <ReviewFilters state={list} role="public" /><button onClick={() => { list.reload(); summary.reload() }}>Tải lại đánh giá</button>
    {list.loading ? <p role="status">Đang tải đánh giá…</p> : list.error ? <p role="alert">{list.error}</p> : !list.result?.items.length ? <p>Chưa có đánh giá phù hợp.</p> : <ReviewList items={list.result.items} role="public" />}
    <Pagination result={list.result} disabled={list.loading} onChange={p => list.change('pageNumber', p)} itemLabel="đánh giá" />
  </section>
}
