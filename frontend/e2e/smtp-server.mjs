// SMTP collector chỉ dành kiểm thử local, không triển khai cùng ứng dụng.
import net from 'node:net'
import http from 'node:http'
const messages = []
function decode(raw) {
  const boundary = raw.indexOf('\r\n\r\n')
  const headers = raw.slice(0, boundary)
  let body = raw.slice(boundary + 4)
  if (/Content-Transfer-Encoding:\s*base64/i.test(headers)) body = Buffer.from(body.replace(/\s/g, ''), 'base64').toString('utf8')
  else if (/Content-Transfer-Encoding:\s*quoted-printable/i.test(headers)) {
    const bytes = body.replace(/=\r?\n/g, '').replace(/=([a-f0-9]{2})/gi, (_, hex) => String.fromCharCode(parseInt(hex, 16)))
    body = Buffer.from(bytes, 'latin1').toString('utf8')
  }
  return body
}
net.createServer(socket => {
  socket.on('error', () => socket.destroy())
  socket.setEncoding('utf8')
  socket.write('220 localhost Test SMTP\r\n')
  let buffer = '', data = false, lines = [], recipients = []
  socket.on('data', chunk => {
    buffer += chunk
    while (buffer.includes('\r\n')) {
      const index = buffer.indexOf('\r\n'), line = buffer.slice(0, index)
      buffer = buffer.slice(index + 2)
      if (data) {
        if (line === '.') {
          const body = decode(lines.join('\r\n'))
          for (const recipient of recipients) messages.push({ recipient, body })
          data = false; lines = []; recipients = []
          socket.write('250 queued locally\r\n')
        } else lines.push(line.replace(/^\.\./, '.'))
      } else if (/^(EHLO|HELO)/i.test(line)) socket.write('250-localhost\r\n250 8BITMIME\r\n')
      else if (/^MAIL FROM/i.test(line)) { recipients = []; socket.write('250 OK\r\n') }
      else if (/^RCPT TO/i.test(line)) { recipients.push(line.match(/<([^>]+)>/)?.[1]); socket.write('250 OK\r\n') }
      else if (/^DATA/i.test(line)) { data = true; socket.write('354 End with dot\r\n') }
      else if (/^QUIT/i.test(line)) { socket.end('221 Bye\r\n') }
      else socket.write('250 OK\r\n')
    }
  })
}).listen(1025, '127.0.0.1')
http.createServer((request, response) => {
  const url = new URL(request.url, 'http://127.0.0.1:1026')
  response.setHeader('Content-Type', 'application/json')
  response.end(JSON.stringify(messages.filter(message => message.recipient === url.searchParams.get('to'))))
}).listen(1026, '127.0.0.1')
