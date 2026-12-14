// Explicit operator verification of ONE approved case on the existing application DB.
// Never seeds users, changes roles/profiles, migrates, deletes, publishes or sends email.
// Credentials arrive through stdin, remain in memory and are never logged or persisted.
import { chromium } from '../frontend/node_modules/playwright/index.mjs'
import { createInterface } from 'node:readline'
import { mkdir,readFile,writeFile } from 'node:fs/promises'

const api='http://localhost:5002/api',origin='http://localhost:5174'
const approved={doctorId:1,workDate:'2026-12-14',startTime:'09:00:00',endTime:'09:30:00',fee:200000,reason:'Kiểm chứng chức năng đặt lịch'}
const journalPath=new URL('../docs/BookingLiveVerification.json',import.meta.url)
const screenshotRoot=new URL('../docs/screenshots/booking-live/',import.meta.url)
let journal={approved,checks:[],realAppointmentPostCount:0,scheduleAttempted:false,appointmentAttempted:false}
try{journal=JSON.parse((await readFile(journalPath,'utf8')).replace(/^\uFEFF/,''))}catch(error){if(error.code!=='ENOENT')throw error}
const save=()=>writeFile(journalPath,JSON.stringify(journal,null,2))
const browser=await chromium.launch({headless:true}),context=await browser.newContext({viewport:{width:1440,height:900},locale:'vi-VN'}),page=await context.newPage()
let token='',roles=[],profile=null
const errors=[]
page.on('pageerror',e=>errors.push(e.message))
page.on('request',request=>{if(request.url()===api+'/patient/appointments'&&request.method()==='POST')journal.realAppointmentPostCount++})
function check(name,ok){if(!ok)throw new Error(name);journal.checks.push({name,passed:true});console.log('PASS: '+name)}
async function get(path){const response=await context.request.get(api+path,{headers:{Authorization:'Bearer '+token}});if(!response.ok())throw new Error('Read failed: '+response.status()+' '+path);return response.json()}
async function capture(name){
 await mkdir(screenshotRoot,{recursive:true})
 await page.evaluate(()=>window.scrollTo({top:0,left:0,behavior:'instant'}))
 await page.screenshot({path:new URL(name+'.jpg',screenshotRoot).pathname.replace(/^\/([A-Za-z]:)/,'$1'),fullPage:true,animations:'disabled',type:'jpeg',quality:80,mask:[page.locator('.bc-patient-information'),page.locator('.bc-account-menu'),page.locator('.bc-booking-success>p').filter({hasText:'Người bệnh:'})]})
}
async function login(credentials){
 if(token)throw new Error('Already authenticated; no repeated login.')
 await page.goto(origin+'/login')
 await page.getByLabel('Email',{exact:true}).fill(credentials.email)
 await page.getByLabel('Mật khẩu',{exact:true}).fill(credentials.password)
 const responsePromise=page.waitForResponse(r=>r.url()===api+'/auth/login'&&r.request().method()==='POST')
 await page.getByRole('button',{name:'Đăng nhập',exact:true}).click()
 const response=await responsePromise
 if(!response.ok())throw new Error('Login failed with HTTP '+response.status()+'. Do not retry automatically.')
 const session=await response.json();token=session.accessToken;roles=session.user.roles
 check('real login accepted',typeof token==='string'&&token.length>0)
 console.log('Authenticated roles: '+roles.join(', '))
 if(!roles.includes('Patient'))throw new Error('Account lacks Patient role. No roles or profiles will be changed.')
 const candidate=await get('/patients/me')
 check('patient profile complete without modification',!!candidate.fullName&&/^\+?[0-9]{9,15}$/.test(candidate.phoneNumber||'')&&!!candidate.dateOfBirth&&[0,1,2].includes(candidate.gender))
 profile=candidate
 await save()
}
async function prepare(){
 if(!token||!profile)throw new Error('Login is required.')
 if(!roles.includes('Admin'))throw new Error('Schedule setup requires an existing authorized Admin session; none available. No authorization bypass.')
 if(journal.scheduleAttempted)throw new Error('A schedule attempt already exists. Read and reconcile the journal; never retry automatically.')
 const doctor=await get('/doctors/'+approved.doctorId)
 check('approved doctor fee unchanged',doctor.consultationFee===approved.fee)
 const specialty=doctor.specialties.find(s=>s.name==='Nội tổng quát')
 check('approved specialty belongs to doctor',!!specialty)
 journal.specialtyId=specialty.id
 const before=await get('/patient/appointments?fromDate='+approved.workDate+'&toDate='+approved.workDate+'&doctorId=1&pageSize=100')
 check('no existing appointment for the approved slot',!before.items.some(a=>a.startTime===approved.startTime&&a.endTime===approved.endTime&&[0,1].includes(a.status)))
 const existing=await get('/admin/schedules?doctorId=1&fromDate='+approved.workDate+'&toDate='+approved.workDate+'&pageSize=100')
 check('no existing schedule will be overwritten',existing.items.length===0)
 journal.scheduleAttempted=true;await save()
 const response=await context.request.post(api+'/admin/schedules',{headers:{Authorization:'Bearer '+token},data:{doctorId:1,workDate:approved.workDate,timeRanges:[{startTime:approved.startTime,endTime:approved.endTime}],note:'Khung giờ được người dùng cho phép để kiểm chứng đặt lịch'}})
 journal.scheduleHttpStatus=response.status();await save()
 if(response.status()!==201)throw new Error('Schedule creation did not return 201. Do not retry automatically.')
 const data=await response.json()
 journal.scheduleId=data.summary.id
 const available=await get('/doctors/1/available-slots?date='+approved.workDate)
 const slot=available.find(s=>s.startTime===approved.startTime&&s.endTime===approved.endTime)
 check('one approved slot returned by real public API',!!slot&&data.timeSlots.length===1)
 journal.timeSlotId=slot.timeSlotId;await save()
}
async function book(){
 if(!token||!journal.timeSlotId)throw new Error('Authenticated patient and verified approved slot required.')
 if(journal.appointmentAttempted)throw new Error('An appointment attempt already exists. Inspect by GET; do not resend.')
 await page.goto(origin+'/doctors/1?date='+approved.workDate)
 const slot=page.getByLabel('09:00–09:30',{exact:true});await slot.waitFor();await slot.locator('..').click()
 const button=page.getByRole('button',{name:'GỬI YÊU CẦU ĐẶT LỊCH KHÁM',exact:true})
 check('real public request CTA enabled',await button.isEnabled())
 await button.click()
 await page.getByRole('heading',{name:'Đặt lịch khám',exact:true}).waitFor()
 await page.getByRole('button',{name:'Tiếp tục',exact:true}).click()
 await page.getByLabel('Lý do khám').fill(approved.reason)
 await page.getByRole('button',{name:'Tiếp tục',exact:true}).click()
 await capture('confirmation-1440')
 check('no appointment POST before final confirmation',journal.realAppointmentPostCount===0)
 journal.appointmentAttempted=true;await save()
 const responsePromise=page.waitForResponse(r=>r.url()===api+'/patient/appointments'&&r.request().method()==='POST',{timeout:30000})
 await page.getByRole('button',{name:'GỬI YÊU CẦU ĐẶT LỊCH KHÁM',exact:true}).click()
 const response=await responsePromise;journal.appointmentHttpStatus=response.status();await save()
 if(response.status()!==201)throw new Error('Appointment POST did not return 201. No automatic retry.')
 const appointment=await response.json()
 journal.appointmentId=appointment.id;journal.appointmentCode=appointment.appointmentCode;journal.status=appointment.status
 await save()
 check('real create response matches approved case',appointment.id>0&&appointment.doctorId===1&&appointment.specialtyId===journal.specialtyId&&appointment.timeSlotId===journal.timeSlotId&&appointment.workDate===approved.workDate&&appointment.startTime===approved.startTime&&appointment.endTime===approved.endTime&&appointment.consultationFee===approved.fee&&appointment.reason===approved.reason&&appointment.status===0)
 await page.getByRole('heading',{name:'Gửi yêu cầu đặt lịch thành công!',exact:true}).waitFor()
 check('real POST displays success toast',await page.locator('.bc-booking-success-toast').isVisible())
 check('real result remains Pending',await page.getByText('Chờ xác nhận',{exact:true}).count()>0)
 await capture('success-1440')
 await page.setViewportSize({width:390,height:900});await capture('success-390')
 await page.getByRole('link',{name:'Xem lịch khám của tôi',exact:true}).click()
 await page.getByText(appointment.appointmentCode,{exact:true}).waitFor()
 check('real appointment visible in patient list without F5',true)
 await capture('patient-list-390')
 const available=await get('/doctors/1/available-slots?date='+approved.workDate)
 check('real booked slot absent from public availability',!available.some(s=>s.timeSlotId===journal.timeSlotId))
 await page.goto(origin+'/doctors/1?date='+approved.workDate)
 await page.getByText('Chưa có lịch khám trong ngày này',{exact:true}).waitFor()
 check('returning to doctor cannot select booked slot',await page.getByLabel('09:00–09:30',{exact:true}).count()===0)
 check('only one real appointment POST',journal.realAppointmentPostCount===1)
 check('no browser runtime errors',errors.length===0)
 journal.completed=true;journal.errors=errors;await save()
}
console.log('Ready. Credentials/actions accepted through stdin; no writes until explicit prepare/book commands.')
if(process.stdin.isTTY)process.stdin.setRawMode(true)
for await(const line of createInterface({input:process.stdin,terminal:false,crlfDelay:Infinity})){
 try{
  const input=JSON.parse(line)
  if(input.action==='login')await login(input)
  else if(input.action==='verify-prepared'){
   if(!token||!profile)throw new Error('Complete authenticated patient required.')
   const doctor=await get('/doctors/1'),specialty=doctor.specialties.find(s=>s.name==='Nội tổng quát')
   check('approved doctor and specialty verified through real API',doctor.consultationFee===approved.fee&&!!specialty)
   journal.specialtyId=specialty.id
   const slots=await get('/doctors/1/available-slots?date='+approved.workDate)
   check('operator-prepared slot matches public API',slots.some(slot=>slot.timeSlotId===journal.timeSlotId&&slot.startTime===approved.startTime&&slot.endTime===approved.endTime))
   await save()
  }
  else if(input.action==='prepare')await prepare()
  else if(input.action==='book')await book()
  else if(input.action==='close'){await browser.close();process.stdin.pause();break}
  else throw new Error('Unsupported action.')
  console.log('DONE: '+input.action)
 }catch(error){console.log('STOP: '+error.message);console.log(JSON.stringify({url:page.url(),alerts:await page.getByRole('alert').allTextContents(),availability:await page.locator('.bc-single-day-availability').allTextContents(),runtimeErrors:errors}));await capture('diagnostic');journal.lastError=error.message;journal.errors=errors;await save()}
}
await browser.close()
