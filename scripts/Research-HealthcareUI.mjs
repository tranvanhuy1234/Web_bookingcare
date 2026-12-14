// Read-only public reference research. Captures are documentation only, never product assets.
import { chromium } from '../frontend/node_modules/playwright/index.mjs'
import { mkdir, readFile, writeFile } from 'node:fs/promises'
const folder = new URL('../docs/screenshots/redesign/', import.meta.url)
await mkdir(folder, { recursive: true })
const browser = await chromium.launch({ headless: true })
try {
  const page = await browser.newPage()
  for (const [name,url,width,height] of [
    ['reference-home-desktop','https://medpro.vn/',1440,1000],
    ['reference-home-mobile','https://medpro.vn/',390,844],
    ['reference-doctors-tablet','https://medpro.vn/dich-vu-y-te/dat-kham-theo-bac-si',768,1024],
    ['reference-facilities-desktop','https://medpro.vn/dich-vu-y-te/dat-kham-tai-co-so',1440,1000],
  ]) {
    try {
      await page.setViewportSize({ width,height }); await page.goto(url,{waitUntil:'domcontentloaded',timeout:25000}); await page.waitForTimeout(1200)
      await page.screenshot({path:new URL(name+'.jpg',folder).pathname.replace(/^\/([A-Za-z]:)/,'$1'),type:'jpeg',quality:65})
      console.log(name+' captured')
    } catch(e) { console.log(name+' unavailable: '+e.name) }
  }
  // Production optimization of our original generated photo; retain original master separately.
  const source=await readFile(new URL('../frontend/src/assets/images/bookingcare-hero-original.png',import.meta.url))
  await page.goto('about:blank')
  const optimized=await page.evaluate(async data => {
    const photo=new Image();photo.src='data:image/png;base64,'+data;await photo.decode()
    const canvas=document.createElement('canvas');canvas.width=1200;canvas.height=800;canvas.getContext('2d').drawImage(photo,0,0,1200,800)
    return canvas.toDataURL('image/webp',.85).split(',')[1]
  },source.toString('base64'))
  await writeFile(new URL('../frontend/src/assets/images/bookingcare-hero.webp',import.meta.url),Buffer.from(optimized,'base64'))
  console.log('Original BookingCare hero optimized to webp')
} finally {await browser.close()}
