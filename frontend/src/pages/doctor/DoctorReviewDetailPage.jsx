import { useParams } from 'react-router-dom'
import ReviewDetailPage from '../../components/review/ReviewDetailPage.jsx'
export default function DoctorReviewDetailPage() { const { id } = useParams(); return <ReviewDetailPage key={id} role="doctor" /> }
