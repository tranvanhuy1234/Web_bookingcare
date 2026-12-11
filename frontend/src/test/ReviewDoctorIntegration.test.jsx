import { fireEvent, render, screen, waitFor } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { beforeEach, expect, it, vi } from 'vitest'
import DoctorCard from '../components/doctor/DoctorCard.jsx'
import DoctorsPage from '../pages/public/DoctorsPage.jsx'
import { doctorService } from '../services/doctorService.js'
vi.mock('../services/doctorService.js', () => ({ doctorService: { list: vi.fn() } }))
vi.mock('../hooks/useSpecialties.js', () => ({ useSpecialties: () => ({ result: { items: [] } }) }))
beforeEach(() => vi.clearAllMocks())
it('doctor card shows server average and total without requesting a summary per card', () => {
  render(<MemoryRouter><DoctorCard doctor={{ doctorId: 21, fullName: 'Doctor', averageRating: 4.43333, totalReviews: 30 }} /></MemoryRouter>)
  expect(screen.getByText('4,4/5')).toBeInTheDocument(); expect(screen.getByText('· 30 đánh giá')).toBeInTheDocument()
})
it('doctor card handles zero reviews as no rating', () => {
  render(<MemoryRouter><DoctorCard doctor={{ doctorId: 21, fullName: 'Doctor', averageRating: null, totalReviews: 0 }} /></MemoryRouter>)
  expect(screen.getByText('Chưa có đánh giá')).toBeInTheDocument()
})
it('rating sort is sent to backend and resets page while retaining fee filter', async () => {
  doctorService.list.mockImplementation(async query => ({ items: [], pageNumber: query.pageNumber, pageSize: 10, totalCount: 20, totalPages: 2, hasNextPage: query.pageNumber === 1, hasPreviousPage: query.pageNumber > 1 }))
  render(<MemoryRouter><DoctorsPage /></MemoryRouter>)
  await screen.findByText('Chưa có bác sĩ phù hợp.')
  fireEvent.change(screen.getByLabelText('Giá từ'), { target: { value: '100000' } })
  await waitFor(() => expect(doctorService.list.mock.calls.at(-1)[0].minFee).toBe('100000'))
  fireEvent.click(screen.getByRole('button', { name: 'Sau' }))
  await waitFor(() => expect(doctorService.list.mock.calls.at(-1)[0].pageNumber).toBe(2))
  fireEvent.change(screen.getByLabelText('Sắp xếp bác sĩ'), { target: { value: 'rating' } })
  await waitFor(() => expect(doctorService.list.mock.calls.at(-1)[0]).toMatchObject({ sortBy: 'rating', pageNumber: 1, minFee: '100000' }))
  fireEvent.change(screen.getByLabelText('Sắp xếp bác sĩ'), { target: { value: 'reviewCount' } })
  await waitFor(() => expect(doctorService.list.mock.calls.at(-1)[0].sortBy).toBe('reviewCount'))
})
