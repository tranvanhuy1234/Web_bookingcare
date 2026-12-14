import { describe, it, expect } from 'vitest'
import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter, useLocation } from 'react-router-dom'
import HomeSearch from './HomeSearch.jsx'
function Location(){const l=useLocation();return <output aria-label="Đường dẫn">{l.pathname+l.search}</output>}
describe('Home search navigation',()=>{
 it('trims and encodes a doctor keyword',async()=>{const user=userEvent.setup();render(<MemoryRouter><HomeSearch/><Location/></MemoryRouter>);await user.type(screen.getByLabelText('Tìm bác sĩ'),'  Minh Anh  ');await user.click(screen.getByRole('button',{name:/Tìm kiếm/}));expect(screen.getByLabelText('Đường dẫn')).toHaveTextContent('/doctors?keyword=Minh+Anh')})
 it('searches the selected specialty catalog',async()=>{const user=userEvent.setup();render(<MemoryRouter><HomeSearch/><Location/></MemoryRouter>);await user.click(screen.getByRole('button',{name:'Chuyên khoa'}));await user.type(screen.getByLabelText('Tìm chuyên khoa'),'Tim');await user.click(screen.getByRole('button',{name:/Tìm kiếm/}));expect(screen.getByLabelText('Đường dẫn')).toHaveTextContent('/specialties?keyword=Tim')})
 it('opens the catalog when keyword is empty',async()=>{const user=userEvent.setup();render(<MemoryRouter><HomeSearch/><Location/></MemoryRouter>);await user.click(screen.getByRole('button',{name:/Tìm kiếm/}));expect(screen.getByLabelText('Đường dẫn')).toHaveTextContent('/doctors');expect(screen.getByLabelText('Đường dẫn')).not.toHaveTextContent('?')})
})
