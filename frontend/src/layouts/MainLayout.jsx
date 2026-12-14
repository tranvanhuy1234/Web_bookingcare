import { Suspense } from 'react'
import { Outlet } from 'react-router-dom'
import Header from '../components/layout/Header.jsx'
import Footer from '../components/layout/Footer.jsx'
export default function MainLayout() { return <><Header /><div className="page-shell" id="main-content" tabIndex={-1}><Suspense fallback={<p className="loading" role="status">Đang tải trang…</p>}><Outlet /></Suspense></div><Footer /></> }
