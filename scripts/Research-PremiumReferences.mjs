// Read-only anonymous reference browsing. No credentials and no product asset copying.
import { chromium } from '../frontend/node_modules/playwright/index.mjs'
import { mkdir,writeFile } from 'node:fs/promises'
const root=new URL('../docs/screenshots/premium/references/',import.meta.url);await mkdir(root,{recursive:true})
const browser=await chromium.launch({headless:true}),results=[]
try{
 const page=await browser.newPage()
 for(const [name,url] of [['medpro','https://medpro.vn/'],['docosan','https://www.docosan.com/'],['zocdoc','https://www.zocdoc.com/'],['practo','https://www.practo.com/'],['vinmec','https://www.vinmec.com/']]){
  try{
   await page.setViewportSize({width:1440,height:1000});await page.goto(url,{waitUntil:'domcontentloaded',timeout:12000});await page.waitForTimeout(500)
   await page.screenshot({path:new URL(name+'-1440.jpg',root).pathname.replace(/^\/([A-Za-z]:)/,'$1'),type:'jpeg',quality:60})
   const title=await page.title()
   await page.setViewportSize({width:390,height:844});await page.screenshot({path:new URL(name+'-390.jpg',root).pathname.replace(/^\/([A-Za-z]:)/,'$1'),type:'jpeg',quality:60})
   results.push({name,url,title,captured:true})
  }catch(e){results.push({name,url,captured:false,error:e.message.split('\n')[0]})}
 }
 await writeFile(new URL('results.json',root),JSON.stringify(results,null,2));console.log(JSON.stringify(results))
}finally{await browser.close()}
