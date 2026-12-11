import { useParams } from 'react-router-dom'
import BookingForm from '../../components/appointment/BookingForm.jsx'
export default function BookingPage() { const { doctorId } = useParams(); return <main><BookingForm key={doctorId} doctorId={doctorId} /></main> }
