import { useParams } from 'react-router-dom'
import ScheduleDetail from '../../components/schedule/ScheduleDetail.jsx'
export default function AdminScheduleDetailPage() { const { id } = useParams(); return <ScheduleDetail admin id={id} /> }
