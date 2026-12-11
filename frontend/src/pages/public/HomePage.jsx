import DoctorSection from '../../components/doctor/DoctorSection.jsx'
import SpecialtySection from '../../components/specialty/SpecialtySection.jsx'
import { useEffect, useState } from 'react'
import { apiClient } from '../../services/apiClient.js'

export default function HomePage() {
  const [connection, setConnection] = useState('connecting')

  useEffect(() => {
    const controller = new AbortController()
    apiClient('/health', { signal: controller.signal })
      .then((data) => {
        setConnection(data.status === 'Healthy' ? 'connected' : 'error')
      })
      .catch((error) => {
        // Bỏ qua request bị hủy khi component unmount hoặc StrictMode chạy lại effect.
        if (error.name !== 'AbortError') setConnection('error')
      })
    return () => controller.abort()
  }, [])

  const messages = {
    connecting: 'Đang kết nối máy chủ…',
    connected: 'Kết nối máy chủ thành công.',
    error: 'Không thể kết nối máy chủ.',
  }

  return (
    <main className="specialty-page">
      <p className="eyebrow">CHĂM SÓC SỨC KHỎE</p>
      <h1>BookingCare</h1>
      <p>Nền tảng đặt lịch khám bệnh trực tuyến.</p>
      <div className={`connection ${connection}`} role="status">
        <span className="dot" aria-hidden="true" />
        {messages[connection]}
      </div>
      <SpecialtySection /><DoctorSection />
    </main>
  )
}
