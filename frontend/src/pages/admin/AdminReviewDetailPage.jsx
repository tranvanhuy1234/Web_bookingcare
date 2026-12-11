import { useParams } from 'react-router-dom'
import ReviewDetailPage from '../../components/review/ReviewDetailPage.jsx'
export default function AdminReviewDetailPage() { const { id } = useParams(); return <ReviewDetailPage key={id} role="admin" /> }
