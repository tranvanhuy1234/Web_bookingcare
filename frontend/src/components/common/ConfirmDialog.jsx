import Modal from './Modal.jsx'
export default function ConfirmDialog({ title, children, busy, error, onConfirm, onClose }) {
  return <Modal title={title} busy={busy} onClose={onClose}><p>{children}</p>{error && <p role="alert">{error}</p>}
    <button disabled={busy} onClick={onConfirm}>{busy ? 'Đang xử lý…' : 'Xác nhận'}</button></Modal>
}

