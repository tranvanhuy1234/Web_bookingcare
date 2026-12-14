import { useState } from 'react'
import fallbackPhoto from '../../assets/images/bookingcare-hero.webp'

// Stock photography illustrates the platform, never an actual doctor profile.
export default function StockImage({ src, alt, ...props }) {
  const [failed, setFailed] = useState(null)
  return <img {...props} src={failed === src ? fallbackPhoto : src} alt={alt} onError={() => setFailed(src)} />
}
