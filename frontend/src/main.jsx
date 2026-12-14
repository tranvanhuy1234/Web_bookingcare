import './dashboard.css'
import './audit.css'
import './chat.css'
import ChatBoundary from './context/ChatBoundary.jsx'
import './reviews.css'
import './notifications.css'
import { NotificationProvider } from './context/NotificationContext.jsx'
import './appointments.css'
import './styles/schedules.css'
import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import { BrowserRouter } from 'react-router-dom'
import App from './App.jsx'
import { AuthProvider } from './context/AuthContext.jsx'
import './index.css'
import './user-management.css'
import './specialties.css'
import './profiles.css'
import './styles/design-system.css'
import './styles/public-site.css'
import './styles/workspace.css'
import './styles/day-booking.css'

createRoot(document.getElementById('root')).render(
  <StrictMode>
    <BrowserRouter>
      <AuthProvider><NotificationProvider><ChatBoundary><App /></ChatBoundary></NotificationProvider></AuthProvider>
    </BrowserRouter>
  </StrictMode>,
)
