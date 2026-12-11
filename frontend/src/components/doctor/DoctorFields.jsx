export default function DoctorFields({ value, onChange, disabled = false }) {
  return <><label>Bằng cấp<input maxLength={100} value={value.qualification || ''} disabled={disabled} onChange={e => onChange({ ...value, qualification: e.target.value })} /></label>
    <label>Số năm kinh nghiệm<input type="number" min="0" max="80" required value={value.experienceYears} disabled={disabled} onChange={e => onChange({ ...value, experienceYears: e.target.value })} /></label>
    <label>Giá khám (đ)<input type="number" min="0" step="0.01" required value={value.consultationFee} disabled={disabled} onChange={e => onChange({ ...value, consultationFee: e.target.value })} /></label>
    <label>Tiểu sử<textarea rows={5} maxLength={10000} value={value.biography || ''} disabled={disabled} onChange={e => onChange({ ...value, biography: e.target.value })} /></label></>
}

