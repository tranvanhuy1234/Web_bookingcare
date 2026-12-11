const labels = ['Rất không hài lòng', 'Không hài lòng', 'Bình thường', 'Hài lòng', 'Rất hài lòng']
export default function StarRating({ value, onChange, disabled }) {
  return <fieldset className="star-rating" disabled={disabled}><legend>Điểm đánh giá</legend>{labels.map((label, index) => <label key={label} className={value >= index + 1 ? 'selected' : ''}>
    <input type="radio" name="review-rating" value={index + 1} checked={value === index + 1} onChange={() => onChange(index + 1)} aria-label={index + 1 + ' sao — ' + label} /><span aria-hidden="true">★</span>
  </label>)}<span>{value ? labels[value - 1] : 'Chưa chọn sao'}</span></fieldset>
}
