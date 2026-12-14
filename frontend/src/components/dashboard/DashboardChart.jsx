import { useState } from 'react'
export default function DashboardChart({ title, rows, label = row => row.label, value = row => row.count }) {
  const [table, setTable] = useState(false), max = Math.max(1, ...rows.map(value))
  return <section className="dashboard-panel"><div className="dashboard-section-heading"><h2>{title}</h2><button onClick={() => setTable(v => !v)} aria-pressed={table}>{table ? 'Xem biểu đồ' : 'Xem bảng số liệu'}</button></div>
    {!rows.length || rows.every(r => value(r) === 0) ? <p>Chưa có lịch hẹn trong khoảng này.</p> : null}
    {table ? <div className="table-wrap"><table><thead><tr><th>Nhóm</th><th>Số lịch hẹn</th></tr></thead><tbody>{rows.map((r, i) => <tr key={i}><th>{label(r)}</th><td>{value(r)}</td></tr>)}</tbody></table></div> :
      <div className="dashboard-bars" role="list" aria-label={title}>{rows.map((r, i) => <div className="dashboard-bar-row" role="listitem" key={i}>
        <span>{label(r)}</span><div className="dashboard-bar-track" aria-hidden="true"><div style={{ width: 100 * value(r) / max + '%' }} /></div><strong>{value(r)}</strong>
      </div>)}</div>}
  </section>
}
