// Retain E2E sources; never run their write fixtures against the application database.
export default (() => {
  throw new Error('E2E disabled by project policy: no separate test databases. See docs/TestingGuide.md.')
})()
