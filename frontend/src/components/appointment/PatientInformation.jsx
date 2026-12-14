import { dateLabel } from '../../utils/dateUtils.js'
export default function PatientInformation({patient}){
 const fields=[['Họ tên',patient.fullName],['Điện thoại',patient.phoneNumber||'Chưa có'],...(patient.email?[['Email',patient.email]]:[]),['Ngày sinh',patient.dateOfBirth?dateLabel(patient.dateOfBirth):'Chưa có'],['Giới tính',['Nam','Nữ','Khác'][patient.gender]??'Chưa có'],...(patient.address?[['Địa chỉ',patient.address]]:[])]
 return <dl className="bc-patient-information">{fields.map(([title,value])=><div key={title}><dt>{title}</dt><dd>{value}</dd></div>)}</dl>
}
