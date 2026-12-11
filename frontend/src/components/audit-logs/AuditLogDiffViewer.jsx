import { auditObject, auditValue } from '../../utils/auditLogUtils.js'
export default function AuditLogDiffViewer({ oldValues, newValues }) {
  const old = auditObject(oldValues), next = auditObject(newValues)
  if (old.error || next.error) return <p>Dữ liệu nhật ký không thể hiển thị.</p>
  const fields = [...new Set([...Object.keys(old.value || {}), ...Object.keys(next.value || {})])].sort()
  return <section className="audit-diff"><h3>Thay đổi được phép hiển thị</h3>{old.value === null && <p>Không có dữ liệu trước thay đổi.</p>}{next.value === null && <p>Không có dữ liệu sau thay đổi.</p>}
    <p>Trường nhạy cảm chỉ có thể ghi tên trường đã đổi; không thể suy ra giá trị bị lược bỏ.</p>
    {fields.length > 0 ? <div className="table-wrap"><table><thead><tr><th>Trường</th><th>Trước</th><th>Sau</th><th>Loại thay đổi</th></tr></thead><tbody>{fields.slice(0, 40).map(key => {
      const a = old.value?.[key], b = next.value?.[key], kind = a === undefined ? 'Được thêm' : b === undefined ? 'Được loại bỏ' : JSON.stringify(a) === JSON.stringify(b) ? 'Không đổi / metadata' : 'Đã thay đổi'
      return <tr key={key}><th>{key}</th><td className="audit-before">{auditValue(a)}</td><td className="audit-after">{auditValue(b)}</td><td>{kind}</td></tr>
    })}</tbody></table></div> : <p>Không có trường được phép hiển thị.</p>}
  </section>
}
