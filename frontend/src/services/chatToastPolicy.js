let current = null
export function registerChatToastPolicy(policy) {
  current = policy
  return () => { if (current === policy) current = null }
}
export function suppressChatToast(id) { return Boolean(current?.(id)) }
