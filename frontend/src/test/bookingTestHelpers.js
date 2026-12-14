import { fireEvent, screen } from '@testing-library/react'
export function chooseBookingDate(value) {
  fireEvent.click(screen.getByRole('button', { name: 'Mở lịch tháng' }))
  fireEvent.change(screen.getByLabelText('Ngày khám'), { target: { value } })
  fireEvent.click(screen.getByRole('button', { name: 'Xem lịch ngày này' }))
}
export function selectedBookingDate() {
  return screen.getByRole('button', { name: 'Mở lịch tháng' }).querySelector('[data-selected-date]').dataset.selectedDate
}
