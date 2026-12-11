export const appointmentStatus = { Pending: 0, Confirmed: 1, Completed: 2, Cancelled: 3, Rejected: 4, NoShow: 5, Rescheduled: 6 }
export const appointmentLabels = ['Chờ xác nhận', 'Đã xác nhận', 'Hoàn thành', 'Đã hủy', 'Đã từ chối', 'Không đến', 'Đã đổi lịch']
export const currency = value => Number(value).toLocaleString('vi-VN') + ' đ'
export const clinicTimestamp = value => value ? new Intl.DateTimeFormat('vi-VN', { timeZone: 'Asia/Ho_Chi_Minh', dateStyle: 'short', timeStyle: 'short' }).format(new Date(/[Zz]|[+-]\d\d:\d\d$/.test(value) ? value : value + 'Z')) : '—'
