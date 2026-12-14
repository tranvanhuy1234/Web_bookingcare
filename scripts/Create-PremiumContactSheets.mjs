// Documentation thumbnails only. Uses installed Chromium and existing local captures.
import { chromium } from '../frontend/node_modules/playwright/index.mjs'
import { readdir,readFile,writeFile,mkdir } from 'node:fs/promises'
const phase=process.argv[2]||'final-polish',root=new URL('../docs/screenshots/premium/'+phase+'/',import.meta.url),out=new URL('contact-sheets/',root)
await mkdir(out,{recursive:true})
const browser=await chromium.launch({headless:true})
try{
 const page=await browser.newPage()
 for(const width of [390,1440]){
  const files=(await readdir(root)).filter(f=>f.endsWith('-'+width+'.jpg')).sort()
  for(let start=0;start<files.length;start+=12){
   const data=await Promise.all(files.slice(start,start+12).map(async name=>({name,data:(await readFile(new URL(name,root))).toString('base64')})))
   const url=await page.evaluate(async({data,width})=>{
    const cellW=width===390?300:400,cellH=width===390?710:430,canvas=document.createElement('canvas');canvas.width=cellW*4;canvas.height=cellH*Math.ceil(data.length/4)
    const ctx=canvas.getContext('2d');ctx.fillStyle='#e8eef5';ctx.fillRect(0,0,canvas.width,canvas.height);ctx.font='12px sans-serif'
    for(let i=0;i<data.length;i++){const img=new Image();img.src='data:image/jpeg;base64,'+data[i].data;await img.decode();const x=(i%4)*cellW,y=Math.floor(i/4)*cellH;ctx.fillStyle='#102a43';ctx.fillText(data[i].name.slice(0,48),x+8,y+18);const crop=Math.min(img.height,width===390?940:1400);ctx.drawImage(img,0,0,img.width,crop,x+6,y+28,cellW-12,Math.min(cellH-36,crop*(cellW-12)/img.width))}
    return canvas.toDataURL('image/jpeg',.8).split(',')[1]
   },{data,width})
   await writeFile(new URL('sheet-'+width+'-'+(start/12+1)+'.jpg',out),Buffer.from(url,'base64'))
  }
 }
}finally{await browser.close()}
