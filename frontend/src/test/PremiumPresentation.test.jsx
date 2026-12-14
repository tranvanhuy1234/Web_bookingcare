import { render,screen,fireEvent } from '@testing-library/react'
import { describe,it,expect } from 'vitest'
import { MemoryRouter } from 'react-router-dom'
import StockImage from '../components/ui/StockImage.jsx'
import Avatar from '../components/ui/Avatar.jsx'
import BookingStepper from '../components/appointment/BookingStepper.jsx'
import HomeFaq from '../components/home/HomeFaq.jsx'
describe('Premium presentation preserves navigation and fallbacks',()=>{
 it('keeps a local illustration when a stock image fails',()=>{render(<StockImage src="/missing-stock.webp" alt="Ảnh minh họa"/>);const photo=screen.getByAltText('Ảnh minh họa');fireEvent.error(photo);expect(photo.getAttribute('src')).toContain('bookingcare-hero.webp')})
 it('uses a neutral avatar when the profile image is unavailable',()=>{render(<Avatar name="Nguyễn Minh Anh" url="/uploads/avatars/missing.png"/>);fireEvent.error(screen.getByRole('presentation'));expect(screen.getByLabelText('Ảnh đại diện Nguyễn Minh Anh')).toHaveTextContent('MA')})
 it('announces the current booking step without adding form controls',()=>{render(<BookingStepper step={1}/>);const current=document.querySelector('[aria-current="step"]');expect(current).toHaveTextContent('Thông tin bệnh nhân');expect(screen.queryByRole('button')).not.toBeInTheDocument()})
 it('links FAQ guidance to the existing patient appointment route',()=>{render(<MemoryRouter><HomeFaq/></MemoryRouter>);expect(screen.getByRole('link',{name:'Lịch khám của tôi',hidden:true})).toHaveAttribute('href','/patient/appointments')})
})
