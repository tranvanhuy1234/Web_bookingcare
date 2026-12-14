const steps=['Chọn lịch khám','Thông tin bệnh nhân','Kiểm tra & xác nhận']
export default function BookingStepper({step,onBack,disabled=false}){
 return <ol className="booking-steps" aria-label="Các bước đặt lịch">{steps.map((name,i)=><li key={name} aria-current={step===i?'step':undefined} className={i<step?'is-complete':''}><span className={'bc-step-number'+(i<step?' is-complete':'')} aria-hidden="true">{i<step?'✓':i+1}</span>{i<step&&onBack?<button type="button" className="bc-step-back" disabled={disabled} onClick={()=>onBack(i)} aria-label={'Quay lại bước '+(i+1)+': '+name}>{name}</button>:<span>{name}</span>}</li>)}</ol>
}
