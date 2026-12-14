import { Link } from 'react-router-dom'
import Icon from './Icon.jsx'
export default function PageHeading({ title, description, eyebrow = 'BOOKINGCARE', children }) {
  return <section className="bc-page-heading"><nav className="bc-breadcrumb" aria-label="Đường dẫn"><Link to="/">Trang chủ</Link><Icon name="chevron" size={14} /><span>{title}</span></nav><p className="eyebrow">{eyebrow}</p><h1>{title}</h1>{description && <p>{description}</p>}{children}</section>
}
