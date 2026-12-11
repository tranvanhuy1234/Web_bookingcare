import { ratingPercent } from '../../utils/ratingUtils.js'
const fields = ['oneStarCount', 'twoStarCount', 'threeStarCount', 'fourStarCount', 'fiveStarCount']
export default function RatingDistribution({ summary }) {
  return <dl className="rating-distribution">{[5, 4, 3, 2, 1].map(star => { const count = summary?.[fields[star - 1]] || 0; return <div key={star}><dt>{star} sao</dt><dd><meter min="0" max="100" value={ratingPercent(count, summary?.totalReviews)} aria-label={'Tỷ lệ ' + star + ' sao'} /> <span>{count}</span></dd></div> })}</dl>
}
