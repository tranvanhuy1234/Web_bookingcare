import RoleDashboard from '../account/RoleDashboard.jsx'
import { Link } from 'react-router-dom'
export default function AdminDashboard() { return <><RoleDashboard role="Admin" /><Link to="/admin/users">Quản lý người dùng</Link></> }
