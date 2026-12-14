export default function Pagination({ result, onChange, disabled, itemLabel = 'tài khoản' }) {
  if (!result) return null
  return <nav className="pagination" aria-label="Phân trang"><button disabled={disabled || !result.hasPreviousPage} onClick={() => onChange(result.pageNumber - 1)}>Trước</button>
    <span> Trang {result.pageNumber} / {result.totalPages} · {result.totalCount} {itemLabel} </span>
    <button disabled={disabled || !result.hasNextPage} onClick={() => onChange(result.pageNumber + 1)}>Sau</button></nav>
}

