// Three-pass visual audit. ALL API/auth/Hub traffic mocked. Never SQL or real auth.
import { chromium } from '../frontend/node_modules/playwright/index.mjs'
import { mkdir,writeFile,readFile } from 'node:fs/promises'
import { clinicToday,addDays } from '../frontend/src/utils/dateUtils.js'
const phase=process.argv[2]||'before', allWidths=process.argv.includes('--all-widths'), onlyPath=process.argv.find(v=>v.startsWith('--path='))?.slice(7)
const root=new URL('../docs/screenshots/premium/'+phase+'/',import.meta.url);await mkdir(root,{recursive:true})
const today=clinicToday(),date=addDays(today,1),stamp=today+'T01:00:00Z'
const mockToken='e30.'+Buffer.from(JSON.stringify({sub:'10',sid:'visual-preview-only',exp:Math.floor(Date.now()/1000)+3600})).toString('base64url')+'.unsigned-mock'
const paged=items=>({items,pageNumber:1,pageSize:10,totalCount:items.length,totalPages:1})
const specialty={id:1,name:'Nội tổng quát',slug:'noi-tong-quat',isActive:true,isDeleted:false,doctorCount:3,activeDoctorCount:3,createdAt:stamp,description:'Dữ liệu minh họa dùng riêng trong kiểm tra giao diện.'}
const doctor={id:1,doctorId:1,userId:20,fullName:'Bác sĩ Minh Anh · Minh họa',email:'doctor@example.invalid',qualification:'Hồ sơ minh họa',experienceYears:8,consultationFee:250000,avatarUrl:'/uploads/avatars/d0c00000000000000000000000000001.png',primarySpecialty:specialty,specialties:[{...specialty,isPrimary:true,specialtyIsActive:true,specialtyIsDeleted:false}],isActive:true,userIsActive:true,isDeleted:false,userIsDeleted:false,createdAt:stamp,biography:'Thông tin minh họa để quan sát bố cục, không phải thông tin bác sĩ thật.'}
const patient={id:1,userId:10,fullName:'Người dùng minh họa',email:'patient@example.invalid',phoneNumber:'0900000000',dateOfBirth:'1995-01-01',gender:0,address:'Địa chỉ minh họa',profileCompletionPercentage:100,isActive:true,userIsActive:true,createdAt:stamp}
const appointment={id:1,appointmentCode:'BC-UI-ONLY',doctorId:1,doctorName:doctor.fullName,specialtyId:1,specialtyName:specialty.name,timeSlotId:1,workDate:date,startTime:'09:00:00',endTime:'09:30:00',consultationFee:250000,status:1,rowVersion:'AAAAAAAAAAE=',createdAt:stamp,patient:{...patient,name:patient.fullName},reason:'Nội dung minh họa',canCancel:true,canConfirm:false,canReject:true,canComplete:true}
const summary={id:1,doctorId:1,doctorName:doctor.fullName,workDate:date,isActive:true,totalSlots:2,availableSlots:1,bookedSlots:1,blockedSlots:0,expiredSlots:0,rowVersion:'AAAAAAAAAAE='}
const slot={status:'Available',id:1,timeSlotId:1,startTime:'09:00:00',endTime:'09:30:00',isAvailable:true,isBooked:false,isBlocked:false,isExpired:false,rowVersion:'AAAAAAAAAAE='}
const review={id:'1',appointmentId:1,appointmentCode:'BC-UI-ONLY',doctorId:1,doctorName:doctor.fullName,reviewerDisplayName:'Người dùng minh họa',rating:4,comment:'Nội dung mô phỏng dùng riêng cho kiểm tra giao diện.',moderationStatus:1,createdAt:stamp,canEdit:true,canReply:true,expectedVersion:'A'.repeat(64)}
const routes=[
 ['Guest','/'],['Guest','/doctors'],['Guest','/doctors/1'],['Guest','/specialties'],['Guest','/specialties/noi-tong-quat'],['Guest','/login'],['Guest','/register'],['Guest','/forgot-password'],['Guest','/reset-password'],['Guest','/huong-dan'],['Guest','/quyen-rieng-tu'],['Guest','/dieu-khoan'],['Guest','/403'],['Guest','/not-found'],
 ...['Patient','Doctor','Admin'].flatMap(role=>[[role,'/'+role.toLowerCase()],...[ '/appointments','/appointments/1','/reviews','/reviews/1'].map(p=>[role,'/'+role.toLowerCase()+p])]),
 ...['Doctor','Patient'].map(role=>[role,'/'+role.toLowerCase()+'/profile']),
 ...['Doctor','Admin'].flatMap(role=>['/schedules','/schedules/1'].map(p=>[role,'/'+role.toLowerCase()+p])),
 ...['users','doctors','patients','specialties'].flatMap(p=>[['Admin','/admin/'+p],['Admin','/admin/'+p+'/1']]),
 ['Admin','/admin/audit-logs'],['Patient','/booking/1'],['Patient','/booking/success/1'],['Patient','/account/profile'],['Patient','/account/change-password'],['Patient','/account/sessions'],['Patient','/notifications'],['Patient','/chat'],['Patient','/chat/1']
]
const browser=await chromium.launch({headless:true}),results=[],interactionChecks=[]
try{
 for(const role of ['Guest','Patient','Doctor','Admin']){
  const context=await browser.newContext(),page=await context.newPage()
  let runtime=[];page.on('pageerror',e=>runtime.push(e.message))
  await page.route('**/hubs/**',r=>r.fulfill({status:401,body:'{}'}))
  await page.route('**/api/**',async r=>{
   const path=new URL(r.request().url()).pathname
   const user={...patient,id:10,roles:[role],isActive:true,isDeleted:false}
   let data=paged([]),status=200
   if(path.endsWith('/auth/refresh')){status=role==='Guest'?401:200;data={accessToken:mockToken,user}}
   else if(path.endsWith('/auth/csrf'))data={requestToken:'mock'}
   else if(path.endsWith('/auth/sessions'))data=[]
   else if(path.endsWith('/users/me'))data=user
   else if(path.endsWith('/dashboard'))data={role:role.toLowerCase(),fromDate:today,toDate:date,groupBy:'day',today,generatedAtUtc:stamp,summary:{totalAppointments:4,pending:1,confirmed:2,completed:1,cancelled:0,completionRate:25},byStatus:[{status:0,count:1},{status:1,count:2},{status:2,count:1}],trend:[{date:today,count:4}],bySpecialty:[{specialtyId:1,specialtyName:specialty.name,count:4}],todayAppointments:2,upcoming:[appointment],counts:role==='Admin'?{activeUsers:8,activeDoctors:3,activePatients:4,activeSpecialties:3}:null}
   else if(path.endsWith('/unread-count'))data={unreadCount:2}
   else if(path.includes('available-dates'))data=[{workDate:date,availableSlotCount:1}]
   else if(path.includes('available-slots'))data=[slot]
   else if(path.endsWith('/rating-summary')||path.endsWith('/reviews/summary'))data={averageRating:4,totalReviews:1,distribution:[{rating:4,count:1}]}
   else if(path.includes('/review-eligibility'))data={canReview:false}
   else if(path.includes('/appointments/1/history'))data=paged([{id:1,newStatus:1,changedAt:stamp}])
   else if(path.endsWith('/appointments/1/chat'))data={canOpen:false}
   else if(path.endsWith('/appointments/1'))data=appointment
   else if(path.endsWith('/appointments'))data=paged([appointment])
   else if(path.endsWith('/schedules/1'))data={summary,note:'Minh họa',timeSlots:[slot]}
   else if(path.endsWith('/schedules'))data=paged([summary])
   else if(path.endsWith('/reviews/1'))data=role==='Admin'?{review,patientId:1,patientName:patient.fullName,canModerate:true}:review
   else if(path.endsWith('/reviews'))data=paged(role==='Admin'?[{review,patientName:patient.fullName}]:[review])
   else if(path.endsWith('/doctors/me')||path.endsWith('/doctors/1'))data=doctor
   else if(path.endsWith('/doctors'))data=paged([doctor,{...doctor,id:2,doctorId:2,fullName:'Bác sĩ Thanh Hà · Minh họa',avatarUrl:'/uploads/avatars/d0c00000000000000000000000000002.png'},{...doctor,id:3,doctorId:3,fullName:'Bác sĩ Thảo An · Minh họa',avatarUrl:'/uploads/avatars/d0c00000000000000000000000000003.png'}])
   else if(/\/specialties\/[^/]+$/.test(path))data=specialty
   else if(path.endsWith('/specialties'))data=paged([specialty,{...specialty,id:2,name:'Tim mạch',slug:'tim-mach'},{...specialty,id:3,name:'Nhi khoa',slug:'nhi-khoa'}])
   else if(path.endsWith('/patients/me')||path.endsWith('/patients/1'))data=patient
   else if(path.endsWith('/patients'))data=paged([patient])
   else if(path.endsWith('/users/1'))data={account:user,failedLoginAttempts:0,hasDoctorProfile:false,hasPatientProfile:true}
   else if(path.endsWith('/users'))data=paged([user])
   else if(path.endsWith('/roles'))data=[{id:1,name:'Admin'},{id:2,name:'Doctor'},{id:3,name:'Patient'}]
   else if(path.endsWith('/notifications'))data=paged([{id:'1',type:1,title:'Lịch khám đã được cập nhật',content:'Thông báo minh họa.',isRead:false,publishedAt:stamp,createdAt:stamp,appointmentId:1,referenceType:'Appointment.Patient',referenceId:'1'}])
   else if(path.endsWith('/chat/conversations/1'))data={conversation:{id:'1',appointmentId:1,appointmentCode:'BC-UI-ONLY'},canSend:true,members:[{userId:10,name:patient.fullName,role:'Patient'},{userId:20,name:doctor.fullName,role:'Doctor'}]}
   else if(path.endsWith('/chat/conversations'))data=paged([{id:'1',participantName:doctor.fullName,participantRole:'Doctor',appointmentCode:'BC-UI-ONLY',lastMessagePreview:'Xin chào, đây là nội dung minh họa.',createdAt:stamp,unreadCount:2}])
   else if(path.endsWith('/messages'))data={items:[{id:'1',senderId:20,senderName:doctor.fullName,content:'Xin chào, đây là nội dung minh họa.',createdAt:stamp,messageType:0}],hasMore:false}
   else if(path.endsWith('/presence'))data=[]
   await r.fulfill({status,contentType:'application/json',body:JSON.stringify(data)})
  })
  if(process.argv.includes('--interactions')){
   await page.setViewportSize({width:1440,height:900})
   if(role==='Guest'){
    await page.goto('http://localhost:5173/',{waitUntil:'networkidle'})
    const faq=page.locator('.bc-faq details').first();await faq.locator('summary').click()
    if(!await faq.getAttribute('open')&&await faq.getAttribute('open')!== '')throw new Error('FAQ failed to open')
    interactionChecks.push({role,action:'FAQ opens',passed:true})
    await page.setViewportSize({width:390,height:900})
    await page.getByRole('button',{name:'Mở menu điều hướng'}).click();await page.getByRole('dialog').waitFor();await page.keyboard.press('Escape')
    if(await page.getByRole('dialog').count())throw new Error('Public menu Escape failed')
    interactionChecks.push({role,action:'Mobile menu Escape',passed:true})
    await page.goto('http://localhost:5173/doctors',{waitUntil:'networkidle'})
    await page.locator('.bc-filter-toggle').click();await page.getByRole('dialog').waitFor();await page.keyboard.press('Escape')
    if(await page.getByRole('dialog').count())throw new Error('Filter Escape failed')
    interactionChecks.push({role,action:'Filter drawer Escape',passed:true})
    await page.setViewportSize({width:1440,height:900})
    await page.getByRole('link',{name:'Chọn lịch khám',exact:true}).first().click()
    await page.waitForURL('**/doctors/1#lich-kham');await page.locator('#lich-kham').waitFor();await page.waitForTimeout(150)
    const panel=await page.locator('#lich-kham').boundingBox()
    if(!panel||panel.y<0||panel.y>500)throw new Error('Availability anchor is not visible')
    interactionChecks.push({role,action:'Doctor CTA scrolls to real availability',passed:true})
   }else{
    await page.goto('http://localhost:5173/'+role.toLowerCase(),{waitUntil:'networkidle'})
    await page.getByRole('button',{name:'Thu gọn thanh bên'}).click()
    if(!await page.locator('.bc-workspace-collapsed').count())throw new Error('Sidebar collapse failed')
    await page.getByRole('button',{name:'Mở rộng thanh bên'}).click()
    interactionChecks.push({role,action:'Sidebar collapse/expand',passed:true})
    await page.setViewportSize({width:390,height:900})
    await page.locator('.bc-workspace-mobile').click();await page.getByRole('dialog').waitFor();await page.keyboard.press('Escape')
    if(await page.getByRole('dialog').count())throw new Error('Workspace menu Escape failed')
    interactionChecks.push({role,action:'Workspace drawer Escape',passed:true})
    await page.locator('.bc-account-menu summary').click();await page.keyboard.press('Escape')
    if(await page.locator('.bc-account-menu').getAttribute('open')!==null)throw new Error('Account dropdown Escape failed')
    interactionChecks.push({role,action:'Account dropdown Escape',passed:true})
    await page.getByRole('button',{name:'Thông báo, 2 chưa đọc'}).click()
    const dropdown=page.getByRole('region',{name:'Thông báo gần đây'});await dropdown.waitFor();const box=await dropdown.boundingBox()
    if(!box||box.x<0||box.x+box.width>390)throw new Error('Notification dropdown exceeds viewport')
    await page.keyboard.press('Escape')
    interactionChecks.push({role,action:'Notification mobile bounds and Escape',passed:true})
   }
   await context.close();continue
  }
  for(const [,path] of routes.filter(r=>r[0]===role&&(!onlyPath||r[1]===onlyPath))){
   runtime=[]
   await page.goto('http://localhost:5173'+path,{waitUntil:'networkidle'})
   await page.waitForFunction(()=>document.querySelector('h1') && ![...document.querySelectorAll('[role=status]')].some(n=>n.textContent.includes('Đang tải')),{},{timeout:12000})
   await page.evaluate(async()=>{document.querySelectorAll('img').forEach(img=>{img.loading='eager'});await Promise.allSettled([...document.images].map(img=>img.decode()));await document.fonts.ready})
   for(const width of allWidths?[360,375,390,430,768,1024,1280,1440,1920]:[390,1440]){
    await page.setViewportSize({width,height:900});await page.waitForTimeout(90)
    await page.evaluate(()=>window.scrollTo(0,0))
    const name=role.toLowerCase()+'-'+(path==='/'?'home':path.slice(1).replaceAll('/','-'))
    if(!allWidths||[390,1440].includes(width))await page.screenshot({path:new URL(name+'-'+width+'.jpg',root).pathname.replace(/^\/([A-Za-z]:)/,'$1'),type:'jpeg',quality:65,fullPage:true})
    const check=await page.evaluate(()=>({overflow:document.documentElement.scrollWidth>innerWidth,brokenImages:[...document.images].filter(i=>i.offsetWidth>0&&i.complete&&!i.naturalWidth).map(i=>i.getAttribute('src')),heading:document.querySelector('h1')?.textContent,body:document.body.innerText.length}))
    results.push({role,path,actualPath:new URL(page.url()).pathname,width,...check,errors:[...runtime]})
   }
  }
  await context.close()
 }
 if(onlyPath){try{const previous=JSON.parse(await readFile(new URL('results.json',root),'utf8')).results;for(const row of previous){if(!results.some(r=>r.role===row.role&&r.path===row.path&&r.width===row.width))results.push(row)}}catch(e){if(e.code!=='ENOENT')throw e}}
 const failures=results.filter(r=>r.overflow||r.errors.length||r.brokenImages.length||r.body<50||r.actualPath!==r.path)
 await writeFile(new URL('results.json',root),JSON.stringify({phase,mode:'ALL API/AUTH/HUB MOCKED',results,interactionChecks,failures},null,2))
 console.log(JSON.stringify({phase,checks:results.length,interactions:interactionChecks.length,failures}))
 if(failures.length)process.exitCode=1
}finally{await browser.close()}
