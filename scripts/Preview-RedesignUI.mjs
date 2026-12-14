// UI-only: ALL API/auth/Hub requests are intercepted. No database or real authentication.
import { chromium } from '../frontend/node_modules/playwright/index.mjs'
import { mkdir, writeFile } from 'node:fs/promises'
const dir=new URL('../docs/screenshots/redesign/',import.meta.url)
await mkdir(dir,{recursive:true})
const browser=await chromium.launch({headless:true}), results=[], errors=[]
const list=items=>({items,pageNumber:1,pageSize:10,totalCount:items.length,totalPages:1})
const doctor={doctorId:1,fullName:'Bác sĩ Minh · Dữ liệu minh họa',qualification:'Bác sĩ chuyên khoa',experienceYears:12,consultationFee:250000,averageRating:4.8,totalReviews:12,primarySpecialty:{id:1,name:'Nội tổng quát'},specialties:[{id:1,name:'Nội tổng quát',slug:'noi-tong-quat',isPrimary:true}],biography:'Hồ sơ dùng riêng cho kiểm tra giao diện, không phải dữ liệu thật.'}
const specialty={id:1,name:'Nội tổng quát',slug:'noi-tong-quat',doctorCount:1,description:'Thông tin chuyên khoa minh họa cho giao diện.'}
try{
 for(const width of [360,390,430,768,1024,1280,1440,1920]){
  let responseMode='normal'
  const context=await browser.newContext({viewport:{width,height:900}}),page=await context.newPage()
  page.on('pageerror',e=>errors.push(e.message))
  await page.route('**/hubs/**',r=>r.fulfill({status:401,body:'{}'}))
  await page.route('**/api/**',async r=>{
   const p=new URL(r.request().url()).pathname
   if(p.includes('/doctors') && responseMode==='offline')return r.abort('internetdisconnected')
   if(p.includes('/doctors') && responseMode==='error')return r.fulfill({status:503,contentType:'application/json',body:JSON.stringify({message:'Lỗi mô phỏng'})})
   if(p.includes('/doctors') && responseMode==='empty')return r.fulfill({status:200,contentType:'application/json',body:JSON.stringify(list([]))})
   if(p.includes('/auth/refresh'))return r.fulfill({status:401,contentType:'application/json',body:'{}'})
   let data=p.includes('/csrf')?{requestToken:'mock'}:p.endsWith('/doctors/1')?doctor:p.endsWith('/specialties/noi-tong-quat')?specialty:p.includes('available')?[]:p.includes('/reviews')?list([]):p.includes('/doctors')?list([doctor]):p.includes('/specialties')?list([specialty]):list([])
   await r.fulfill({status:200,contentType:'application/json',body:JSON.stringify(data)})
  })
  for(const [name,path] of [['home','/'],['doctors','/doctors?keyword=Minh'],['doctor','/doctors/1'],['specialties','/specialties'],['login','/login'],['guide','/huong-dan']]){
   await page.goto('http://localhost:5173'+path,{waitUntil:'networkidle'})
   const overflow=await page.evaluate(()=>document.documentElement.scrollWidth>innerWidth)
   results.push({width,path,overflow})
   if([390,1440].includes(width))await page.screenshot({path:new URL(name+'-'+width+'.jpg',dir).pathname.replace(/^\/([A-Za-z]:)/,'$1'),fullPage:true,type:'jpeg',quality:70})
  }
  if(width===390){await page.goto('http://localhost:5173/');await page.getByRole('button',{name:'Mở menu điều hướng'}).click();await page.getByRole('dialog').waitFor();await page.keyboard.press('Escape');results.push({mobileDrawerClosed:await page.getByRole('dialog').count()===0})}
  if(width===390||width===1440){
   for(const mode of ['empty','error','offline']){responseMode=mode;await page.goto('http://localhost:5173/doctors',{waitUntil:'networkidle'});results.push({width,state:mode,overflow:await page.evaluate(()=>document.documentElement.scrollWidth>innerWidth),visible:mode==='empty'?await page.getByText('Chưa có bác sĩ phù hợp.').isVisible():await page.getByRole('alert').isVisible()})}
   responseMode='normal';await page.goto('http://localhost:5173/route-khong-ton-tai',{waitUntil:'networkidle'});await page.reload({waitUntil:'networkidle'});results.push({width,state:'404-refresh',overflow:await page.evaluate(()=>document.documentElement.scrollWidth>innerWidth)})
  }
  await context.close()
 }
 await writeFile(new URL('verification.json',dir),JSON.stringify({mode:'ALL API/AUTH/HUB MOCKED',results,errors},null,2))
 console.log(JSON.stringify({checks:results.length,overflow:results.filter(r=>r.overflow),errors}))
 if(errors.length||results.some(r=>r.overflow))process.exitCode=1
}finally{await browser.close()}
