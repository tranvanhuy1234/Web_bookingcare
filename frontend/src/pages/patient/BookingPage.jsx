import { useParams } from 'react-router-dom'
import BookingForm from '../../components/appointment/BookingForm.jsx'
export default function BookingPage() { const { doctorId } = useParams(); return <main className="bc-booking-flow-page"><BookingForm key={doctorId} doctorId={doctorId} /></main> }
