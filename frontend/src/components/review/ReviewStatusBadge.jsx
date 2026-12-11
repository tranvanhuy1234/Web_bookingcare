import { reviewStatusLabels } from '../../constants/reviewStatus.js'
export default function ReviewStatusBadge({ status, isDeleted }) { return <span className={'review-status review-status-' + status}>{isDeleted ? 'Đã xóa · ' : ''}{reviewStatusLabels[status] || 'Không xác định'}</span> }
