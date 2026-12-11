let session = null
let revision = 0
let blocked = false
let refresher = null
const listeners = new Set()
export const authRuntime = {
  get session() { return session },
  get revision() { return revision },
  get blocked() { return blocked },
  setSession(value) { session = value; blocked = false; revision++; listeners.forEach(listener => listener(session)) },
  clear() { session = null; blocked = true; revision++; listeners.forEach(listener => listener(null)) },
  invalidate() { blocked = true; revision++ },
  subscribe(listener) { listeners.add(listener); return () => listeners.delete(listener) },
  configureRefresh(value) { refresher = value },
  refresh() { return refresher ? refresher() : Promise.reject(new Error('Chưa thể khôi phục phiên.')) },
}
