import WorkspaceLayout from './WorkspaceLayout.jsx'
const links=[['/doctor','Khu vực bác sĩ','grid'],['/doctor/appointments','Lịch khám','calendar'],['/doctor/schedules','Lịch làm việc','clock'],['/doctor/reviews','Đánh giá','star'],['/doctor/profile','Hồ sơ bác sĩ','doctor'],['/chat','Tin nhắn','chat'],['/notifications','Thông báo','bell'],['/account/profile','Thông tin tài khoản','user']]
export default function DoctorLayout(){return <WorkspaceLayout title="Bác sĩ" links={links}/>}
