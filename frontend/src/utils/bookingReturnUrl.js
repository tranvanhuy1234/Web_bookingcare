export function bookingReturnUrl(value) {
  if (typeof value !== 'string' || !value.startsWith('/') || value.includes('\\') || [...value].some(c => c.charCodeAt(0) <= 32)) return null
  try {
    const url = new URL(value, 'http://internal.invalid')
    return url.origin === 'http://internal.invalid' && /^\/booking\/(?:[1-9]\d*|success\/[1-9]\d*)$/.test(url.pathname) ? url.pathname + url.search : null
  } catch { return null }
}
