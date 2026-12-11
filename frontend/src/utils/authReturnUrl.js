import { bookingReturnUrl } from './bookingReturnUrl.js'
// Only known internal destinations; preserve the existing booking return policy.
export function authReturnUrl(value) {
  if (typeof value === 'string' && /^\/chat(?:\/[1-9]\d{0,18})?$/.test(value) && (value === '/chat' || BigInt(value.slice(6)) <= 9223372036854775807n)) return value
  return value === '/notifications' ? value : bookingReturnUrl(value)
}
