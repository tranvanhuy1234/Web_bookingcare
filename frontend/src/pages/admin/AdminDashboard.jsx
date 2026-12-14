import { lazy, Suspense } from 'react'
const DashboardPage = lazy(() => import('../../components/dashboard/DashboardPage.jsx'))
export default function AdminDashboard() { return <Suspense fallback={<p role="status">Đang tải tổng quan…</p>}><DashboardPage role="admin" /></Suspense> }
