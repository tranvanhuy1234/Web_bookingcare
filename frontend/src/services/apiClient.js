import { authRuntime } from './authRuntime.js'

const baseUrl = import.meta.env.VITE_API_BASE_URL?.replace(/\/$/, '')
export class ApiError extends Error {
  constructor(message, status, problem = null) {
    super(message)
    this.name = 'ApiError'
    this.status = status
    this.problem = problem
  }
}
async function send(url, options) {
  try { return await fetch(url, options) }
  catch (error) {
    if (error.name === 'AbortError') throw error
    throw new ApiError('Không thể kết nối máy chủ. Vui lòng kiểm tra mạng và thử lại.', 0)
  }
}
async function parse(response, responseType = 'json') {
  if (response.status === 204) return null
  if (response.ok && responseType === 'blob') return response.blob()
  const contentType = response.headers.get('content-type') ?? ''
  const data = contentType.includes('json') ? await response.json() : await response.text()
  if (!response.ok) throw new ApiError(data?.detail || data?.title || (response.status === 429 ? 'Quá nhiều yêu cầu. Hãy thử lại sau.' : 'Yêu cầu không thành công.'), response.status, data)
  return data
}
export async function apiClient(path, options = {}) {
  if (!baseUrl) throw new ApiError('Thiếu VITE_API_BASE_URL.', 0)
  const { auth = false, retryOn401 = true, responseType = 'json', ...request } = options
  const method = (request.method || 'GET').toUpperCase()
  const run = async () => {
    const headers = new Headers(request.headers)
    const accessToken = auth ? authRuntime.session?.accessToken : null
    if (accessToken) headers.set('Authorization', `Bearer ${accessToken}`)
    let body = request.body
    if (body !== undefined && body !== null && typeof body !== 'string' && !(body instanceof FormData)) {
      headers.set('Content-Type', 'application/json')
      body = JSON.stringify(body)
    }
    if (!['GET', 'HEAD', 'OPTIONS'].includes(method) && path.startsWith('/auth/')) {
      const csrfHeaders = accessToken ? { Authorization: `Bearer ${accessToken}` } : {}
      const csrf = await parse(await send(`${baseUrl}/auth/csrf`, { credentials: 'include', headers: csrfHeaders, signal: request.signal }))
      headers.set('X-CSRF-TOKEN', csrf.requestToken)
    }
    return send(`${baseUrl}/${path.replace(/^\//, '')}`, { ...request, method, body, headers, credentials: 'include' })
  }
  let response = await run()
  // Chỉ retry challenge từ Authentication middleware, không retry lỗi mạng hoặc 401 nghiệp vụ.
  if (response.status === 401 && auth && retryOn401 && response.headers.get('WWW-Authenticate')?.includes('Bearer')) {
    await authRuntime.refresh()
    response = await run()
  }
  return parse(response, responseType)
}
