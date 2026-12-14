import WorkspaceLayout from './WorkspaceLayout.jsx'
const links=[['/patient','Khu vực bệnh nhân','grid'],['/patient/appointments','Lịch khám','calendar'],['/patient/profile','Hồ sơ bệnh nhân','user'],['/patient/reviews','Đánh giá','star'],['/chat','Tin nhắn','chat'],['/notifications','Thông báo','bell'],['/account/profile','Thông tin tài khoản','user']]
export default function PatientLayout(){return <WorkspaceLayout title="Bệnh nhân" links={links}/>}
