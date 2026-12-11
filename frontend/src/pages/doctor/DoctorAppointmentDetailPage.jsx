import { useParams } from 'react-router-dom'
import AppointmentDetail from '../../components/appointment/AppointmentDetail.jsx'
export default function DoctorAppointmentDetailPage() { const { id } = useParams(); return <AppointmentDetail role="doctor" id={id} /> }
