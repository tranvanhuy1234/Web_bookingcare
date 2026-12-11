import { useState } from 'react'
export default function PatientFields({ value, onChange, disabled = false }) {
  const [today] = useState(() => new Date().toISOString().slice(0, 10))
  return <><label>Ngày sinh<input type="date" max={today} value={value.dateOfBirth || ''} disabled={disabled} onChange={e => onChange({ ...value, dateOfBirth: e.target.value || null })} /></label>
    <label>Giới tính<select value={value.gender ?? ''} disabled={disabled} onChange={e => onChange({ ...value, gender: e.target.value === '' ? null : Number(e.target.value) })}><option value="">Chưa cung cấp</option><option value="0">Nam</option><option value="1">Nữ</option><option value="2">Khác</option></select></label>
    <label>Địa chỉ<textarea maxLength={500} rows={3} value={value.address || ''} disabled={disabled} onChange={e => onChange({ ...value, address: e.target.value || null })} /></label></>
}

