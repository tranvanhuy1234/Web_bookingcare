import { useParams } from 'react-router-dom'
import ScheduleDetail from '../../components/schedule/ScheduleDetail.jsx'
export default function DoctorScheduleDetailPage() { const { id } = useParams(); return <ScheduleDetail id={id} /> }
