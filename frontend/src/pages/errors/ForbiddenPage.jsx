import { Link } from 'react-router-dom'
export default function ForbiddenPage() { return <main><h1>403 · Không đủ quyền truy cập</h1><p>Vai trò hiện tại không được phép vào khu vực này.</p><Link to="/">Về trang chủ</Link></main> }
