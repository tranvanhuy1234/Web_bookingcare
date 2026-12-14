import cardiology from '../assets/images/stock/specialty-cardiology.webp'
import pediatrics from '../assets/images/stock/specialty-pediatrics.webp'
import general from '../assets/images/stock/healthcare-consultation.webp'
// Frontend illustrations only. Never writes or replaces the backend imageUrl.
const illustrations={ 'tim-mach':cardiology, 'nhi-khoa':pediatrics, 'noi-tong-quat':general, 'noi-khoa':general }
export function specialtyIllustration(slug){return illustrations[slug]||null}
