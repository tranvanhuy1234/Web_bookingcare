import Icon from '../ui/Icon.jsx'
export default function SpecialtySelector({specialties,value,onChange,disabled=false}){
 if(specialties.length===1)return <div className="bc-fixed-specialty"><Icon name="doctor" size={20}/><div><span>Chuyên khoa khám</span><strong>{specialties[0].name}</strong></div></div>
 return <label className="bc-specialty-selector">Chuyên khoa khám<select value={value} disabled={disabled} onChange={e=>onChange(e.target.value)}><option value="" disabled>Chọn chuyên khoa</option>{specialties.map(s=><option key={s.id} value={s.id}>{s.name}</option>)}</select></label>
}
