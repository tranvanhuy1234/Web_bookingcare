import { formatRating } from '../../utils/ratingUtils.js'
export default function RatingDisplay({ value, total }) {
  if (value == null || total === 0) return <p className="rating-display">Chưa có đánh giá</p>
  return <p className="rating-display"><span aria-hidden="true">★</span> <strong>{formatRating(value)}/5</strong>{total != null && <span> · {total} đánh giá</span>}</p>
}
