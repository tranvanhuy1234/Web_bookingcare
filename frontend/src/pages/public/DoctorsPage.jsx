import { useState } from 'react'
import { useSearchParams } from 'react-router-dom'
import { doctorService } from '../../services/doctorService.js'
import { useProfileList } from '../../hooks/useProfileQueries.js'
import DoctorFilters from '../../components/doctor/DoctorFilters.jsx'
import DoctorList from '../../components/doctor/DoctorList.jsx'
import Pagination from '../../components/common/Pagination.jsx'
import Drawer from '../../components/ui/Drawer.jsx'
import PageHeading from '../../components/ui/PageHeading.jsx'
import Icon from '../../components/ui/Icon.jsx'
import { SkeletonCards, ErrorState } from '../../components/ui/States.jsx'
export default function DoctorsPage() {
 const [params]=useSearchParams(), [open,setOpen]=useState(false)
 const state=useProfileList(doctorService.list,{keyword:params.get('keyword')||''})
 const filters=<><DoctorFilters state={state}/><button className="secondary" onClick={()=>[...['keyword','specialtyId','minFee','maxFee','minExperience','maxExperience'].map(k=>[k,'']),['sortBy','Name'],['sortDirection','ASC']].forEach(([k,v])=>state.change(k,v))}>Xóa bộ lọc</button></>
 return <main className="bc-directory"><PageHeading title="Đội ngũ bác sĩ" description="Tìm hiểu hồ sơ, chuyên khoa và lịch khám để lựa chọn phù hợp."/><button className="bc-filter-toggle secondary" onClick={()=>setOpen(true)}><Icon name="filter" size={18}/>Lọc & sắp xếp</button><div className="bc-directory-layout"><aside className="bc-directory-filter"><h2>Bộ lọc tìm kiếm</h2>{filters}</aside><section className="bc-directory-results">{state.loading?<SkeletonCards label="Đang tải bác sĩ…" count={4}/>:state.error?<ErrorState message={state.error} onRetry={state.reload}/>:<><p className="bc-result-count">{state.result?.totalCount??0} bác sĩ được tìm thấy</p><DoctorList doctors={state.result?.items} specialtyId={state.query.specialtyId}/></>}<Pagination itemLabel="bác sĩ" result={state.result} disabled={state.loading} onChange={v=>state.change('pageNumber',v)}/></section></div>{open&&<Drawer title="Lọc bác sĩ" onClose={()=>setOpen(false)}>{filters}<button onClick={()=>setOpen(false)}>Xem kết quả</button></Drawer>}</main>
}
