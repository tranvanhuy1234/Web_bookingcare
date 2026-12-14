const InformationPage = lazy(() => import('../pages/public/InformationPage.jsx'))
import { lazy, Suspense } from 'react'
const ChatPage = lazy(() => import('../pages/chat/ChatPage.jsx'))
import MyReviewsPage from '../pages/patient/MyReviewsPage.jsx'
import PatientReviewDetailPage from '../pages/patient/PatientReviewDetailPage.jsx'
import DoctorReviewsPage from '../pages/doctor/DoctorReviewsPage.jsx'
import DoctorReviewDetailPage from '../pages/doctor/DoctorReviewDetailPage.jsx'
import ManageReviewsPage from '../pages/admin/ManageReviewsPage.jsx'
import AdminReviewDetailPage from '../pages/admin/AdminReviewDetailPage.jsx'
import NotificationsPage from '../pages/account/NotificationsPage.jsx'
const BookingPage = lazy(() => import('../pages/patient/BookingPage.jsx'))
const BookingSuccessPage = lazy(() => import('../pages/patient/BookingSuccessPage.jsx'))
import MyAppointmentsPage from '../pages/patient/MyAppointmentsPage.jsx'
import PatientAppointmentDetailPage from '../pages/patient/PatientAppointmentDetailPage.jsx'
import DoctorAppointmentsPage from '../pages/doctor/DoctorAppointmentsPage.jsx'
import DoctorAppointmentDetailPage from '../pages/doctor/DoctorAppointmentDetailPage.jsx'
import ManageAppointmentsPage from '../pages/admin/ManageAppointmentsPage.jsx'
import AdminAppointmentDetailPage from '../pages/admin/AdminAppointmentDetailPage.jsx'
import DoctorSchedulesPage from '../pages/doctor/DoctorSchedulesPage.jsx'
import DoctorScheduleDetailPage from '../pages/doctor/DoctorScheduleDetailPage.jsx'
import ManageSchedulesPage from '../pages/admin/ManageSchedulesPage.jsx'
import AdminScheduleDetailPage from '../pages/admin/AdminScheduleDetailPage.jsx'
import { Route, Routes } from 'react-router-dom'
const SpecialtiesPage = lazy(() => import('../pages/public/SpecialtiesPage.jsx'))
const SpecialtyDetailPage = lazy(() => import('../pages/public/SpecialtyDetailPage.jsx'))
import ManageSpecialtiesPage from '../pages/admin/ManageSpecialtiesPage.jsx'
import AdminSpecialtyDetailPage from '../pages/admin/AdminSpecialtyDetailPage.jsx'
const DoctorsPage = lazy(() => import('../pages/public/DoctorsPage.jsx'))
const DoctorDetailPage = lazy(() => import('../pages/public/DoctorDetailPage.jsx'))
import ManageDoctorsPage from '../pages/admin/ManageDoctorsPage.jsx'
import AdminDoctorDetailPage from '../pages/admin/AdminDoctorDetailPage.jsx'
import ManagePatientsPage from '../pages/admin/ManagePatientsPage.jsx'
import AdminPatientDetailPage from '../pages/admin/AdminPatientDetailPage.jsx'
import DoctorProfilePage from '../pages/doctor/DoctorProfilePage.jsx'
import PatientProfilePage from '../pages/patient/PatientProfilePage.jsx'
import DoctorLayout from '../layouts/DoctorLayout.jsx'
import PatientLayout from '../layouts/PatientLayout.jsx'
import MainLayout from '../layouts/MainLayout.jsx'
import AuthLayout from '../layouts/AuthLayout.jsx'
import ProtectedRoute from './ProtectedRoute.jsx'
import PublicRoute from './PublicRoute.jsx'
import RoleRoute from './RoleRoute.jsx'
const HomePage = lazy(() => import('../pages/public/HomePage.jsx'))
const LoginPage = lazy(() => import('../pages/public/LoginPage.jsx'))
const RegisterPage = lazy(() => import('../pages/public/RegisterPage.jsx'))
import ForgotPasswordPage from '../pages/public/ForgotPasswordPage.jsx'
import ResetPasswordPage from '../pages/public/ResetPasswordPage.jsx'
import ChangePasswordPage from '../pages/account/ChangePasswordPage.jsx'
import SessionsPage from '../pages/account/SessionsPage.jsx'
import AdminDashboard from '../pages/admin/AdminDashboard.jsx'
import DoctorDashboard from '../pages/doctor/DoctorDashboard.jsx'
import PatientDashboard from '../pages/patient/PatientDashboard.jsx'
import ForbiddenPage from '../pages/errors/ForbiddenPage.jsx'
import NotFoundPage from '../pages/errors/NotFoundPage.jsx'
import ProfilePage from '../pages/account/ProfilePage.jsx'
import ManageUsersPage from '../pages/admin/ManageUsersPage.jsx'
import UserDetailPage from '../pages/admin/UserDetailPage.jsx'
import AdminLayout from '../layouts/AdminLayout.jsx'
import AccountLayout from '../layouts/AccountLayout.jsx'
const AuditLogPage = lazy(() => import('../pages/admin/AuditLogPage.jsx'))
export default function AppRoutes() {
  return <Routes><Route element={<MainLayout />}>
    <Route path="/" element={<HomePage />} /><Route path="/huong-dan" element={<InformationPage />} /><Route path="/quyen-rieng-tu" element={<InformationPage />} /><Route path="/dieu-khoan" element={<InformationPage />} /><Route path="/doctors" element={<DoctorsPage />} /><Route path="/doctors/:id" element={<DoctorDetailPage />} /><Route path="/specialties" element={<SpecialtiesPage />} /><Route path="/specialties/:slug" element={<SpecialtyDetailPage />} />
    <Route element={<AuthLayout />}>
      <Route element={<PublicRoute />}><Route path="/login" element={<LoginPage />} /><Route path="/register" element={<RegisterPage />} /></Route>
      <Route path="/forgot-password" element={<ForgotPasswordPage />} /><Route path="/reset-password" element={<ResetPasswordPage />} />
    </Route>
    <Route element={<ProtectedRoute />}>
      <Route element={<RoleRoute roles={['Patient']} />}><Route path="/booking/:doctorId" element={<BookingPage />} /><Route path="/booking/success/:id" element={<BookingSuccessPage />} /></Route><Route path="/notifications" element={<NotificationsPage />} /><Route element={<RoleRoute roles={['Patient', 'Doctor']} />}><Route path="/chat" element={<Suspense fallback={<p role="status">Đang tải giao diện Chat…</p>}><ChatPage /></Suspense>} /><Route path="/chat/:conversationId" element={<ChatPage />} /></Route><Route path="/account" element={<AccountLayout />}><Route path="profile" element={<ProfilePage />} /><Route path="change-password" element={<ChangePasswordPage />} /><Route path="sessions" element={<SessionsPage />} /></Route>
      <Route element={<RoleRoute roles={['Admin']} />}><Route path="/admin" element={<AdminLayout />}><Route index element={<AdminDashboard />} /><Route path="audit-logs" element={<Suspense fallback={<p role="status">Đang tải nhật ký…</p>}><AuditLogPage /></Suspense>} /><Route path="reviews" element={<ManageReviewsPage />} /><Route path="reviews/:id" element={<AdminReviewDetailPage />} /><Route path="appointments" element={<ManageAppointmentsPage />} /><Route path="appointments/:id" element={<AdminAppointmentDetailPage />} /><Route path="schedules" element={<ManageSchedulesPage />} /><Route path="schedules/:id" element={<AdminScheduleDetailPage />} /><Route path="users" element={<ManageUsersPage />} /><Route path="users/:id" element={<UserDetailPage />} /><Route path="specialties" element={<ManageSpecialtiesPage />} /><Route path="specialties/:id" element={<AdminSpecialtyDetailPage />} /><Route path="doctors" element={<ManageDoctorsPage />} /><Route path="doctors/:id" element={<AdminDoctorDetailPage />} /><Route path="patients" element={<ManagePatientsPage />} /><Route path="patients/:id" element={<AdminPatientDetailPage />} /></Route></Route>
      <Route element={<RoleRoute roles={['Doctor']} />}><Route path="/doctor" element={<DoctorLayout />}><Route index element={<DoctorDashboard />} /><Route path="reviews" element={<DoctorReviewsPage />} /><Route path="reviews/:id" element={<DoctorReviewDetailPage />} /><Route path="appointments" element={<DoctorAppointmentsPage />} /><Route path="appointments/:id" element={<DoctorAppointmentDetailPage />} /><Route path="schedules" element={<DoctorSchedulesPage />} /><Route path="schedules/:id" element={<DoctorScheduleDetailPage />} /><Route path="profile" element={<DoctorProfilePage />} /></Route></Route>
      <Route element={<RoleRoute roles={['Patient']} />}><Route path="/patient" element={<PatientLayout />}><Route index element={<PatientDashboard />} /><Route path="reviews" element={<MyReviewsPage />} /><Route path="reviews/:id" element={<PatientReviewDetailPage />} /><Route path="appointments" element={<MyAppointmentsPage />} /><Route path="appointments/:id" element={<PatientAppointmentDetailPage />} /><Route path="profile" element={<PatientProfilePage />} /></Route></Route>
    </Route>
    <Route path="/403" element={<ForbiddenPage />} /><Route path="*" element={<NotFoundPage />} />
  </Route></Routes>
}
