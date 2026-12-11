import { useParams } from 'react-router-dom'
import AppointmentDetail from '../../components/appointment/AppointmentDetail.jsx'
export default function PatientAppointmentDetailPage() { const { id } = useParams(); return <AppointmentDetail role="patient" id={id} /> }
