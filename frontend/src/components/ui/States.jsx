import Icon from './Icon.jsx'
export function SkeletonCards({ label = 'Đang tải dữ liệu…', count = 4 }) {
  return <div role="status" aria-label={label}><span className="sr-only">{label}</span><div className="bc-skeleton-grid" aria-hidden="true">{Array.from({ length: count }, (_, i) => <div className="bc-skeleton-card" key={i}><div /><span /><span /><span /></div>)}</div></div>
}
export function EmptyState({ title = 'Chưa có dữ liệu', children }) {
  return <div className="bc-empty-state"><span><Icon name="search" size={32} /></span><h3>{title}</h3>{children && <p>{children}</p>}</div>
}
export function ErrorState({ message, onRetry }) {
  return <div className="bc-error-state" role="alert"><Icon name="info" /><div><strong>Chưa thể tải thông tin</strong><p>{message}</p></div>{onRetry && <button type="button" onClick={onRetry}>Thử lại</button>}</div>
}
