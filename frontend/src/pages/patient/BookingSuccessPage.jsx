import { useCallback, useContext, useEffect, useRef, useState } from 'react'
import { useLocation, useNavigate, useParams } from 'react-router-dom'
import AppointmentDetail from '../../components/appointment/AppointmentDetail.jsx'
import BookingSuccessToast from '../../components/appointment/BookingSuccessToast.jsx'
import { patientService } from '../../services/patientService.js'
import { NotificationContext } from '../../context/notificationContextValue.js'
export default function BookingSuccessPage() {
  const { id } = useParams(), location = useLocation(), navigate = useNavigate()
  const notifications = useContext(NotificationContext), handled = useRef(false)
  const [created] = useState(() => location.state?.createdId === Number(id) &&
    Number.isFinite(location.state?.createdAt) && Date.now() - location.state.createdAt >= 0 && Date.now() - location.state.createdAt < 15000)
  const [patientName,setPatientName]=useState('')
  useEffect(()=>{const controller=new AbortController();patientService.me(controller.signal).then(patient=>{if(!controller.signal.aborted)setPatientName(patient.fullName||'')}).catch(()=>{});return ()=>controller.abort()},[id])
  const [showToast, setShowToast] = useState(created)
  const dismiss = useCallback(() => setShowToast(false), [])
  useEffect(() => { window.scrollTo({ top: 0, left: 0, behavior: 'instant' }) }, [id])
  useEffect(() => {
    if (!created || handled.current) return
    handled.current = true
    // Consume the transient marker so refresh/back never replays a creation toast.
    navigate(location.pathname, { replace: true, state: null })
    void Promise.resolve(notifications?.refreshNotifications?.()).catch(() => {})
  }, [created, location.pathname, navigate, notifications])
  return <>{showToast && <BookingSuccessToast onClose={dismiss} />}<AppointmentDetail role="patient" id={id} patientName={patientName} success /></>
}
