import WorkspaceLayout from './WorkspaceLayout.jsx'
const links=[['/account/profile','Hồ sơ','user'],['/account/change-password','Đổi mật khẩu','lock'],['/account/sessions','Phiên đăng nhập','shield']]
export default function AccountLayout(){return <WorkspaceLayout title="Tài khoản" links={links}/>}
