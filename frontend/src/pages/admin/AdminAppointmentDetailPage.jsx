import { useParams } from 'react-router-dom'
import AppointmentDetail from '../../components/appointment/AppointmentDetail.jsx'
export default function AdminAppointmentDetailPage() { const { id } = useParams(); return <AppointmentDetail role="admin" id={id} /> }
