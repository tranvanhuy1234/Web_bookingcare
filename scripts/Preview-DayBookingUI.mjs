// UI-only checks. Every API/auth/Hub request is intercepted; no real SQL or appointment writes.
import { chromium } from '../frontend/node_modules/playwright/index.mjs'
import { mkdir,writeFile } from 'node:fs/promises'
import { clinicToday,addDays } from '../frontend/src/utils/dateUtils.js'
import { fullBookingDate } from '../frontend/src/utils/bookingDateUtils.js'
const root=new URL('../docs/screenshots/booking-completion/',import.meta.url)
await mkdir(root,{recursive:true})
const origin='http://localhost:5173',today=clinicToday(),day=addDays(today,1),stamp=new Date().toISOString()
const token='e30.'+Buffer.from(JSON.stringify({sub:'10',sid:'day-booking-preview-only',exp:Math.floor(Date.now()/1000)+3600})).toString('base64url')+'.unsigned-mock'
const patient={id:10,fullName:'Người bệnh minh họa',email:'preview@example.invalid',phoneNumber:'0900000000',dateOfBirth:'1995-01-01',gender:0,address:'Thông tin mô phỏng để kiểm tra giao diện',roles:['Patient']}
const specialties=[{id:1,name:'Nội tổng quát',isPrimary:true},{id:2,name:'Tim mạch'}]
const doctor={doctorId:1,id:1,fullName:'Bác sĩ Minh Anh · Minh họa',qualification:'Hồ sơ minh họa',consultationFee:250000,experienceYears:8,primarySpecialty:specialties[0],specialties,avatarUrl:'/uploads/avatars/d0c00000000000000000000000000001.png'}
const slots=[
 {timeSlotId:41,startTime:'08:00:00',endTime:'08:30:00'},
 {timeSlotId:42,startTime:'08:30:00',endTime:'09:00:00'},
 {timeSlotId:43,startTime:'09:15:00',endTime:'09:45:00'},
 {timeSlotId:44,startTime:'13:30:00',endTime:'14:00:00'},
 {timeSlotId:45,startTime:'14:00:00',endTime:'14:30:00'},
 {timeSlotId:46,startTime:'18:30:00',endTime:'19:00:00'},
]
const appointment={id:51,appointmentCode:'BC-UI-ONLY',doctorId:1,doctorName:doctor.fullName,specialtyId:1,specialtyName:specialties[0].name,timeSlotId:41,workDate:day,startTime:'08:00:00',endTime:'08:30:00',consultationFee:250000,status:0,rowVersion:'AAAAAAAAAAE=',createdAt:stamp,canCancel:true,reason:'Nội dung mô phỏng giữ trong bộ nhớ'}
const paged=items=>({items,pageNumber:1,pageSize:10,totalCount:items.length,totalPages:1})
const browser=await chromium.launch({headless:true}),context=await browser.newContext({locale:'vi-VN'}),page=await context.newPage()
const errors=[],checks=[],captures=[],requests=[],mockPosts=[]
let mode='normal',preflightLost=false,guest=false,created=false
page.on('pageerror',e=>errors.push(e.message))
await context.route('**/hubs/**',r=>r.fulfill({status:401,body:'{}'}))
await context.route('**/api/**',async r=>{
 const req=r.request(),url=new URL(req.url()),path=url.pathname
 requests.push({path,method:req.method(),date:url.searchParams.get('date')})
 let data=paged([]),status=200
 if(path.endsWith('/auth/refresh')){status=guest?401:200;data={accessToken:token,user:patient}}
 else if(path.endsWith('/auth/csrf'))data={requestToken:'mock'}
 else if(path.endsWith('/users/me')||path.endsWith('/patients/me'))data=patient
 else if(path.endsWith('/auth/sessions'))data=[]
 else if(path.endsWith('/notifications/unread-count'))data={unreadCount:created?1:0}
 else if(path.endsWith('/unread-count'))data={unreadCount:0}
 else if(path.endsWith('/doctors/1')||path.endsWith('/doctors/2'))data={...doctor,doctorId:path.endsWith('/2')?2:1}
 else if(path.endsWith('/rating-summary'))data={averageRating:null,totalReviews:0,distribution:[]}
 else if(path.endsWith('/available-slots')){
  if(mode==='error'){status=503;data={detail:'Mất kết nối mô phỏng'}}
  else if(mode==='empty'||preflightLost||url.searchParams.get('date')===today)data=[]
  else{
   if(mode==='race')await new Promise(resolve=>setTimeout(resolve,url.searchParams.get('date')===day?350:20))
   data=url.searchParams.get('date')===addDays(day,1)?[{timeSlotId:61,startTime:'15:00:00',endTime:'15:30:00'}]:created?slots.filter(slot=>slot.timeSlotId!==41):slots
  }
 }
 else if(path.endsWith('/available-dates'))data=[{workDate:day,availableSlotCount:6}].filter(row=>row.workDate>=url.searchParams.get('fromDate')&&row.workDate<=url.searchParams.get('toDate'))
 else if(path.endsWith('/patient/appointments')&&req.method()==='POST'){
  mockPosts.push(req.postDataJSON())
  await new Promise(resolve=>setTimeout(resolve,200))
  if(mode==='conflict'){status=409;data={detail:'Khung giờ vừa hết chỗ. Vui lòng chọn lại.',errorCode:'TIME_SLOT_NOT_AVAILABLE'}}
  else if(mode==='network')return r.abort('failed')
  else {created=true;data=appointment}
 }
 else if(path.endsWith('/appointments/51/history'))data=paged([{id:1,newStatus:0,changedAt:stamp,changedBy:patient.fullName}])
 else if(path.endsWith('/appointments/51/chat'))data={canOpen:false}
 else if(path.endsWith('/appointments/51'))data=appointment
 else if(path.endsWith('/appointments'))data=paged([appointment])
 await r.fulfill({status,contentType:'application/json',body:JSON.stringify(data)}).catch(()=>{})
})
function check(name,ok){if(!ok)throw new Error(name);checks.push({name,passed:true})}
async function selectedDate(){return page.locator('[data-selected-date]').getAttribute('data-selected-date')}
async function chooseDate(value){await page.getByRole('button',{name:'Mở lịch tháng'}).click();await page.getByLabel('Ngày khám',{exact:true}).fill(value);await page.getByRole('button',{name:'Xem lịch ngày này'}).click()}
async function screenshot(name){
 if(!name.startsWith('calendar-'))await page.evaluate(()=>window.scrollTo({top:0,left:0,behavior:'instant'}))
 await page.evaluate(async()=>{await document.fonts.ready;await Promise.allSettled([...document.images].map(i=>i.decode()))})
 check(name+' has no horizontal page overflow',await page.evaluate(()=>document.documentElement.scrollWidth<=innerWidth+1))
 const path=name+'.jpg'
 await page.screenshot({path:new URL(path,root).pathname.replace(/^\/([A-Za-z]:)/,'$1'),fullPage:!name.startsWith('calendar-'),animations:'disabled',type:'jpeg',quality:80})
 captures.push(path)
}
async function booking(){
 mode='normal';preflightLost=false
 await page.goto(origin+'/booking/1?specialtyId=1&slotId=41&date='+day+'&preview='+Date.now())
 await page.getByLabel('08:00–08:30',{exact:true}).waitFor()
}
async function review(){
 await page.getByRole('button',{name:'Tiếp tục',exact:true}).click()
 await page.getByLabel('Lý do khám').fill('Nội dung mô phỏng giữ trong bộ nhớ')
 await page.getByRole('button',{name:'Tiếp tục',exact:true}).click()
 await page.getByRole('button',{name:'GỬI YÊU CẦU ĐẶT LỊCH KHÁM',exact:true}).waitFor()
}
try{
 for(const width of [360,390,430,768,1024,1440,1920]){
  await page.setViewportSize({width,height:900})
  await booking()
  check('single selected date '+width,await selectedDate()===day)
  await screenshot('booking-select-'+width)
  await page.getByRole('button',{name:'Mở lịch tháng'}).click()
  const dialog=page.getByRole('dialog');await dialog.waitFor()
  const box=await dialog.boundingBox()
  check('calendar inside viewport '+width,box.x>=0&&box.x+box.width<=width+1&&box.y>=0&&box.y+box.height<=900)
  await screenshot('calendar-'+width)
  await page.keyboard.press('Escape')
  check('Escape closes calendar '+width,await dialog.count()===0)
  await page.getByRole('button',{name:'Tiếp tục',exact:true}).click()
  await page.getByLabel('Lý do khám').fill('Nội dung mô phỏng giữ trong bộ nhớ')
  await screenshot('patient-info-'+width)
  await page.getByRole('button',{name:'Tiếp tục',exact:true}).click()
  await screenshot('confirmation-'+width)
  check('no early POST '+width,mockPosts.length===0)
 }
 await page.setViewportSize({width:390,height:900})
 await page.goto(origin+'/doctors/1')
 await page.getByText('Chưa có lịch khám trong ngày này',{exact:true}).waitFor()
 check('defaults to Vietnam today',await selectedDate()===today)
 check('public CTA always visible and disabled before slot choice',await page.getByRole('button',{name:'GỬI YÊU CẦU ĐẶT LỊCH KHÁM'}).isVisible()&&!await page.getByRole('button',{name:'GỬI YÊU CẦU ĐẶT LỊCH KHÁM'}).isEnabled())
 await screenshot('public-empty-390')
 for(const width of [360,430,768,1024,1440,1920]){
  await page.setViewportSize({width,height:900})
  const button=page.getByRole('button',{name:'GỬI YÊU CẦU ĐẶT LỊCH KHÁM'});await button.scrollIntoViewIfNeeded()
  check('public CTA not clipped or covered '+width,await button.evaluate(node=>{const rect=node.getBoundingClientRect(),hit=document.elementFromPoint(rect.x+rect.width/2,rect.y+rect.height/2);return rect.height>=48&&rect.x>=0&&rect.right<=innerWidth+1&&node.contains(hit)}))
  await screenshot('public-empty-'+width)
 }
 await page.setViewportSize({width:390,height:900})
 const beforeSearch=requests.filter(r=>r.path.endsWith('available-dates')).length
 await page.getByRole('button',{name:'Xem ngày có lịch tiếp theo'}).click()
 const next=page.locator('.bc-next-available');await next.waitFor()
 check('next-date search is explicit',requests.filter(r=>r.path.endsWith('available-dates')).length===beforeSearch+1&&await selectedDate()===today)
 await next.click()
 await page.getByLabel('08:00–08:30',{exact:true}).locator('..').click()
 await screenshot('public-selected-390')
 check('public CTA enabled for a valid choice',await page.getByRole('button',{name:'GỬI YÊU CẦU ĐẶT LỊCH KHÁM'}).isEnabled())
 await page.setViewportSize({width:1440,height:900})
 await screenshot('public-selected-1440')
 await page.getByRole('button',{name:'Mở lịch tháng'}).click()
 await page.getByRole('dialog').getByRole('button',{name:fullBookingDate(addDays(day,1)),exact:true}).click()
 await page.getByLabel('15:00–15:30',{exact:true}).waitFor()
 check('calendar day selection clears old time',!await page.getByRole('button',{name:'GỬI YÊU CẦU ĐẶT LỊCH KHÁM'}).isEnabled())
 mode='race'
 await chooseDate(day)
 await chooseDate(addDays(day,1))
 await page.getByLabel('15:00–15:30',{exact:true}).waitFor()
 await page.waitForTimeout(450)
 check('old delayed date response cannot replace selected date',await page.getByLabel('08:00–08:30',{exact:true}).count()===0&&await selectedDate()===addDays(day,1))
 await page.getByLabel('15:00–15:30',{exact:true}).locator('..').click()
 await page.getByLabel('Chuyên khoa khám').selectOption('2')
 await page.getByLabel('15:00–15:30',{exact:true}).waitFor()
 check('specialty changes clear time choice',!await page.getByLabel('15:00–15:30',{exact:true}).isChecked()&&!await page.getByRole('button',{name:'GỬI YÊU CẦU ĐẶT LỊCH KHÁM'}).isEnabled())
 mode='error'
 await chooseDate(day)
 await page.getByRole('alert').waitFor()
 await screenshot('public-api-error-1440')
 check('API error is not an empty day',await page.getByText('Chưa có lịch khám trong ngày này',{exact:true}).count()===0)
 mode='normal'
 await page.getByRole('button',{name:'Thử lại',exact:true}).click()
 await page.getByLabel('08:00–08:30',{exact:true}).waitFor()
 await booking();await review()
 const countBefore=mockPosts.length
 preflightLost=true
 await page.getByRole('button',{name:'GỬI YÊU CẦU ĐẶT LỊCH KHÁM',exact:true}).click()
 await page.getByRole('alert').filter({hasText:'Khung giờ vừa không còn khả dụng'}).waitFor()
 check('preflight lost slot does not POST',mockPosts.length===countBefore)
 await screenshot('booking-slot-lost-1440')
 preflightLost=false
 await page.getByRole('button',{name:'Ngày tiếp theo'}).click()
 await page.getByLabel('15:00–15:30',{exact:true}).locator('..').click()
 await page.getByRole('button',{name:'Tiếp tục',exact:true}).click()
 check('reason survives lost slot',await page.getByLabel('Lý do khám').inputValue()==='Nội dung mô phỏng giữ trong bộ nhớ')
 await booking();await review();mode='conflict'
 await page.getByRole('button',{name:'GỬI YÊU CẦU ĐẶT LỊCH KHÁM',exact:true}).click()
 await page.getByRole('alert').filter({hasText:'Khung giờ vừa hết chỗ'}).waitFor()
 await page.getByLabel('08:00–08:30',{exact:true}).waitFor()
 check('POST conflict clears selection',!await page.getByLabel('08:00–08:30',{exact:true}).isChecked())
 await booking();await review();mode='network'
 await page.getByRole('button',{name:'GỬI YÊU CẦU ĐẶT LỊCH KHÁM',exact:true}).click()
 await page.getByRole('alert').filter({hasText:'Chưa xác định kết quả'}).waitFor()
 await screenshot('booking-network-1440')
 await booking();await review()
 const final=page.getByRole('button',{name:'GỬI YÊU CẦU ĐẶT LỊCH KHÁM',exact:true}),count=mockPosts.length
 await final.evaluate(button=>{button.click();button.click()})
 await page.getByRole('heading',{name:'Gửi yêu cầu đặt lịch thành công!',exact:true}).waitFor()
 check('double confirm causes one mocked POST',mockPosts.length===count+1)
 check('existing POST contract retained',JSON.stringify(Object.keys(mockPosts.at(-1)).sort())===JSON.stringify(['doctorId','expectedConsultationFee','reason','specialtyId','timeSlotId'].sort()))
 await page.locator('.bc-booking-success-toast').waitFor()
 check('success toast after POST',true)
 await page.getByRole('button',{name:'Thông báo, 1 chưa đọc'}).waitFor()
 check('notification count read from server after POST',true)
 check('success opens at the top',await page.evaluate(()=>scrollY===0))
 check('success shows real Pending status',await page.getByText('Chờ xác nhận',{exact:true}).count()>0&&await page.getByText('Yêu cầu đặt lịch của bạn đã được gửi.',{exact:false}).count()>0)
 for(const width of [360,390,430,768,1024,1440,1920]){
  await page.setViewportSize({width,height:900});await screenshot('success-'+width)
 }
 await page.reload();await page.getByRole('heading',{name:'Gửi yêu cầu đặt lịch thành công!',exact:true}).waitFor()
 check('reload does not replay toast',await page.locator('.bc-booking-success-toast').count()===0)
 await page.getByRole('link',{name:'Xem lịch khám của tôi',exact:true}).click()
 await page.getByText('BC-UI-ONLY',{exact:true}).waitFor()
 check('appointment appears in patient list',true)
 await page.goto(origin+'/doctors/1?date='+day);await page.getByLabel('08:30–09:00',{exact:true}).waitFor()
 check('return to doctor reads occupied slot from new API data',await page.getByLabel('08:00–08:30',{exact:true}).count()===0)
 check('no runtime errors',errors.length===0)
 console.log(JSON.stringify({passed:true,checks:checks.length,captures:captures.length,mockedPosts:mockPosts.length,errors},null,2))
}catch(error){ console.log('Failed URL:',page.url()); console.log((await page.locator('body').innerText()).slice(0,2000)); await page.screenshot({path:'docs/screenshots/booking-completion/failure.jpg',fullPage:true}); throw error }finally{
 await writeFile(new URL('results.json',root),JSON.stringify({checks,captures,mockedPosts:mockPosts.length,requests,errors,realApiRequests:0,note:'ALL API/auth/Hub mocked. Not live authenticated/fullstack/SQL concurrency verification.'},null,2))
 await browser.close()
}
