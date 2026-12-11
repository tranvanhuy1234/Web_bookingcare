import DoctorCard from './DoctorCard.jsx'
export default function DoctorList({ doctors }) {
  return doctors?.length ? <div className="specialty-grid">{doctors.map(d => <DoctorCard key={d.doctorId} doctor={d} />)}</div> : <p>Chưa có bác sĩ phù hợp.</p>
}

