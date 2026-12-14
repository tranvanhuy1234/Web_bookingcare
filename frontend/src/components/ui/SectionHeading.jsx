import { Link } from 'react-router-dom'
import Icon from './Icon.jsx'
export default function SectionHeading({ eyebrow, title, description, to, linkLabel = 'Xem tất cả' }) {
  return <div className="bc-section-heading"><div>{eyebrow && <p className="eyebrow">{eyebrow}</p>}<h2>{title}</h2>{description && <p>{description}</p>}</div>{to && <Link className="bc-text-link" to={to}>{linkLabel}<Icon name="arrow" size={18} /></Link>}</div>
}
