export function formatRating(value) { return value == null ? 'Chưa có đánh giá' : new Intl.NumberFormat('vi-VN', { minimumFractionDigits: 1, maximumFractionDigits: 1 }).format(value) }
export function ratingPercent(count, total) { return total > 0 ? Math.max(0, Math.min(100, count * 100 / total)) : 0 }
