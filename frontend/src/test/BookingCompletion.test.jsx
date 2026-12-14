import { StrictMode } from 'react'
import { act,fireEvent,render,screen,waitFor } from '@testing-library/react'
import { MemoryRouter,Route,Routes,useLocation } from 'react-router-dom'
import { afterEach,beforeEach,expect,it,vi } from 'vitest'
import BookingSuccessToast from '../components/appointment/BookingSuccessToast.jsx'
import BookingSuccessPage from '../pages/patient/BookingSuccessPage.jsx'
import { NotificationContext } from '../context/notificationContextValue.js'
import { patientService } from '../services/patientService.js'
import { validCreatedAppointment } from '../utils/bookingResponse.js'
vi.mock('../services/patientService.js',()=>({patientService:{me:vi.fn()}}))
vi.mock('../components/appointment/AppointmentDetail.jsx',()=>({default:({patientName})=><p>Kết quả từ API · {patientName}</p>}))
beforeEach(()=>{vi.clearAllMocks();patientService.me.mockResolvedValue({fullName:'Bệnh nhân từ API'});window.scrollTo=vi.fn()})
afterEach(()=>vi.useRealTimers())
function Marker(){const location=useLocation();return <div aria-label="Transient marker">{JSON.stringify(location.state)}</div>}
function resultPage(state){
 const refresh=vi.fn().mockResolvedValue(undefined)
 render(<StrictMode><NotificationContext.Provider value={{refreshNotifications:refresh}}><MemoryRouter initialEntries={[{pathname:'/booking/success/51',state}]}><Routes><Route path="/booking/success/:id" element={<><BookingSuccessPage/><Marker/></>}/></Routes></MemoryRouter></NotificationContext.Provider></StrictMode>)
 return refresh
}
it('success toast has an accessible close button and is not a stored notification',()=>{
 const dismiss=vi.fn();render(<BookingSuccessToast onClose={dismiss}/>)
 expect(screen.getByRole('status')).toHaveTextContent('Đặt lịch khám thành công!')
 fireEvent.click(screen.getByRole('button',{name:'Đóng thông báo đặt lịch thành công'}))
 expect(dismiss).toHaveBeenCalledTimes(1)
})
it('success toast expires after five seconds and cancels its timer on unmount',()=>{
 vi.useFakeTimers();const dismiss=vi.fn(),view=render(<BookingSuccessToast onClose={dismiss}/>)
 act(()=>vi.advanceTimersByTime(4999));expect(dismiss).not.toHaveBeenCalled()
 act(()=>vi.advanceTimersByTime(1));expect(dismiss).toHaveBeenCalledTimes(1)
 view.unmount();act(()=>vi.advanceTimersByTime(10000));expect(dismiss).toHaveBeenCalledTimes(1)
})
it('a newly created appointment consumes its marker and refreshes stored notification reads once in StrictMode',async()=>{
 const refresh=resultPage({createdId:51,createdAt:Date.now()})
 expect(screen.getByRole('status')).toHaveTextContent('Đặt lịch khám thành công!')
 await waitFor(()=>expect(screen.getByLabelText('Transient marker')).toHaveTextContent('null'))
 expect(refresh).toHaveBeenCalledTimes(1)
 expect(await screen.findByText('Kết quả từ API · Bệnh nhân từ API')).toBeVisible()
})
it.each([null,{createdId:52,createdAt:Date.now()},{createdId:51,createdAt:Date.now()-60000}])('direct, mismatched or stale result navigation does not announce a new creation: %j',async state=>{
 const refresh=resultPage(state)
 await screen.findByText('Kết quả từ API · Bệnh nhân từ API')
 expect(screen.queryByRole('status')).not.toBeInTheDocument()
 expect(refresh).not.toHaveBeenCalled()
})
const request={doctorId:20,specialtyId:1,timeSlotId:41}
const selected={startTime:'09:00:00',endTime:'09:30:00'}
const response={id:51,appointmentCode:'BC-REAL-RESPONSE',...request,workDate:'2026-12-29',...selected,status:0,consultationFee:200000}
it('accepts the existing AppointmentDto response without changing Pending to Confirmed',()=>{
 expect(validCreatedAppointment(response,request,response.workDate,selected)).toBe(true)
 expect(response.status).toBe(0)
})
it.each([null,{...response,id:0},{...response,appointmentCode:''},{...response,doctorId:21},{...response,timeSlotId:42},{...response,status:99},{...response,workDate:'2026-12-30'},{...response,startTime:'10:00:00'},{...response,consultationFee:'200000'}])('incomplete or mismatched success responses cannot trigger success feedback: %j',value=>{
 expect(validCreatedAppointment(value,request,response.workDate,selected)).toBe(false)
})
