import RatingDisplay from './RatingDisplay.jsx'
import RatingDistribution from './RatingDistribution.jsx'
export default function RatingSummary({ summary }) { return <section className="rating-summary" aria-label="Tổng hợp đánh giá"><RatingDisplay value={summary?.averageRating} total={summary?.totalReviews || 0} /><RatingDistribution summary={summary} /></section> }
