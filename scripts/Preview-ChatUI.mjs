// All API/Hub/auth traffic is mocked. No database, real sessions, uploads or SMTP.
import { chromium } from '../frontend/node_modules/playwright/index.mjs'
const origin = process.env.BOOKINGCARE_UI_PREVIEW_ORIGIN || 'http://localhost:5173'
const browser = await chromium.launch({ headless: true })
const errors = [], writes = [], id = '9007199254740993', mid = '9007199254740994'
const now = new Date().toISOString(), pageResult = items => ({ items, pageNumber: 1, pageSize: 20, totalCount: items.length, totalPages: 1 })
let messages = [], muted = false, archived = false
const conversation = () => ({ id, appointmentId: 50, appointmentCode: 'BC-CHAT-UI', participantName: 'Synthetic doctor', participantRole: 'Doctor', createdAt: now, canSend: true, isReadOnly: false, unreadCount: 2, isMuted: muted, isArchived: archived, lastMessagePreview: messages.at(-1)?.content || 'Chat preview' })
const detail = () => ({ conversation: conversation(), canSend: true, isReadOnly: false, appointmentStatus: 1, workDate: now.slice(0,10), members: [{ userId: 10, name: 'Synthetic patient', role: 'Patient' }, { userId: 20, name: 'Synthetic doctor', role: 'Doctor' }] })
try {
  const context = await browser.newContext({ viewport: { width: 390, height: 844 } })
  const page = await context.newPage(); page.on('pageerror', e => errors.push(e.message))
  await page.route('**/hubs/**', route => route.fulfill({ status: 401, contentType: 'application/json', body: '{}' }))
  await page.route('**/api/**', async route => {
    const req = route.request(), url = new URL(req.url()), path = url.pathname, method = req.method()
    let data, status = 200
    if (path.endsWith('/auth/csrf')) data = { requestToken: 'mock' }
    else if (path.endsWith('/auth/refresh')) data = { accessToken: 'synthetic-ui-only', user: { id: 10, fullName: 'Synthetic patient', roles: ['Patient'] } }
    else if (path.endsWith('/notifications/unread-count')) data = { unreadCount: 0 }
    else if (path.includes('/notifications')) data = pageResult([])
    else if (path.endsWith('/chat/conversations/unread-count')) data = { unreadCount: 2 }
    else if (path.endsWith('/chat/conversations')) data = pageResult([conversation()])
    else if (path.endsWith('/presence')) data = [{ userId: 10, isOnline: true }, { userId: 20, isOnline: false }]
    else if (path.endsWith('/messages') && method === 'POST') {
      writes.push('send'); const body = req.postDataJSON(); data = { ...body, id: mid, conversationId: id, senderId: 10, senderName: 'Synthetic patient', messageType: 0, createdAt: now, expectedVersion: 'A'.repeat(64), canEdit: true, canDelete: true }; messages = [data]; status = 201
    } else if (path.endsWith('/messages')) data = { items: url.searchParams.has('afterId') ? [] : [...messages].reverse(), nextCursor: null, hasMore: false }
    else if (path.endsWith('/read')) { writes.push('read'); status = 204 }
    else if (/\/(mute|unmute|archive|unarchive)$/.test(path)) { writes.push(path.split('/').at(-1)); muted = path.endsWith('/mute') || muted && !path.endsWith('/unmute'); archived = path.endsWith('/archive') || archived && !path.endsWith('/unarchive'); status = 204 }
    else if (path === '/api/chat/conversations/' + id) data = detail()
    else data = pageResult([])
    await route.fulfill({ status, contentType: 'application/json', ...(status === 204 ? {} : { body: JSON.stringify(data) }) })
  })
  await page.goto(origin + '/chat/' + id)
  await page.getByLabel('Tin nhắn', { exact: true }).fill('Synthetic chat text')
  await page.getByRole('button', { name: 'Gửi tin nhắn', exact: true }).click()
  await page.getByText('Synthetic chat text', { exact: true }).first().waitFor()
  await page.getByText('Đã gửi', { exact: true }).waitFor()
  const overflowElements=await page.evaluate(()=>[...document.querySelectorAll('body *')].filter(n=>n.getBoundingClientRect().right>innerWidth+1).slice(0,12).map(n=>({tag:n.tagName,class:n.className,right:n.getBoundingClientRect().right})))
  console.log(JSON.stringify({overflowElements}))
  await page.evaluate(()=>window.scrollTo(0,0))
  await page.screenshot({path:'docs/screenshots/redesign/chat-390.jpg',fullPage:true,type:'jpeg',quality:70})
  const mobileOverflow = await page.evaluate(() => document.documentElement.scrollWidth > innerWidth)
  await page.setViewportSize({ width: 1440, height: 900 })
  await page.screenshot({path:'docs/screenshots/redesign/chat-1440.jpg',fullPage:true,type:'jpeg',quality:70})
  const desktopOverflow = await page.evaluate(() => document.documentElement.scrollWidth > innerWidth)
  await page.getByRole('button', { name: 'Thông tin', exact: true }).click()
  await page.getByRole('button', { name: 'Tắt thông báo tin mới', exact: true }).click()
  await page.getByRole('button', { name: 'Bật thông báo tin mới', exact: true }).waitFor()
  await page.getByRole('button', { name: 'Lưu trữ cuộc trò chuyện', exact: true }).click()
  await page.getByRole('button', { name: 'Bỏ lưu trữ', exact: true }).waitFor()
  console.log(JSON.stringify({ mode: 'ALL API/HUB/AUTH MOCKED', longStringIds: true, send: true, mute: true, archive: true, mobileOverflow, desktopOverflow, writes, runtimeErrors: errors }))
  if (mobileOverflow || desktopOverflow || errors.length || writes.filter(x => x === 'send').length !== 1) throw new Error('Chat UI preview failed')
  await context.close()
} finally { await browser.close() }
