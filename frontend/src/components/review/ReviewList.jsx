import ReviewCard from './ReviewCard.jsx'
export default function ReviewList({ items, role }) { return <div className="review-list">{items.map(r => <ReviewCard key={r.id} review={r} role={role} />)}</div> }
