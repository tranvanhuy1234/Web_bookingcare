export const ROLES = { Admin: 'Admin', Doctor: 'Doctor', Patient: 'Patient' }
export const roleHome = roles => roles.includes('Admin') ? '/admin' : roles.includes('Doctor') ? '/doctor' : '/patient'
