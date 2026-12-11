import { useEffect, useRef, useState } from 'react'
import { useNavigate } from 'react-router-dom'
import Modal from '../common/Modal.jsx'
import { specialtyService } from '../../services/specialtyService.js'
function slugPreview(value) {
  return value.normalize('NFD').replace(/[\u0300-\u036f]/g, '').replaceAll('đ', 'd').replaceAll('Đ', 'D').toLowerCase().replace(/[^a-z0-9]+/g, '-').replace(/^-|-$/g, '').slice(0, 150)
}
export default function SpecialtyFormModal({ specialty, onClose, onSaved }) {
  const navigate = useNavigate()
  const [name, setName] = useState(specialty?.name || ''), [description, setDescription] = useState(specialty?.description || '')
  const [file, setFile] = useState(null), [preview, setPreview] = useState(''), [error, setError] = useState(''), [busy, setBusy] = useState(false), [saved, setSaved] = useState(null)
  const submitting = useRef(false)
  useEffect(() => () => { if (preview) URL.revokeObjectURL(preview) }, [preview])
  function select(e) {
    const value = e.target.files[0]
    if (value && (!/\.(jpe?g|png|webp)$/i.test(value.name) || value.size > 5242880 || value.size === 0)) { setError('Chọn JPG, PNG, WEBP tối đa 5 MB.'); e.target.value = ''; setFile(null); setPreview(''); return }
    setError(''); setFile(value || null); setPreview(value ? URL.createObjectURL(value) : '')
  }
  async function submit(e) {
    e.preventDefault()
    if (submitting.current) return
    if (!name.trim() || name.length > 100 || description.length > 2000) { setError('Tên bắt buộc, tối đa 100 ký tự; mô tả tối đa 2000 ký tự.'); return }
    submitting.current = true; setBusy(true); setError('')
    let persisted = saved
    try {
      if (!persisted) {
        persisted = specialty ? await specialtyService.update(specialty.id, { name, description }) : await specialtyService.create({ name, description })
        setSaved(persisted)
      }
      if (file) await specialtyService.uploadImage(persisted.id, file)
      onSaved(); onClose()
    } catch (failure) {
      setError(persisted ? 'Thông tin đã lưu nhưng ảnh chưa được tải lên. Thử lại chỉ tải ảnh, không tạo lại chuyên khoa. ' + failure.message : failure.message)
    } finally { submitting.current = false; setBusy(false) }
  }
  return <Modal title={specialty ? 'Chỉnh sửa chuyên khoa' : 'Thêm chuyên khoa'} busy={busy} onClose={() => { if (saved) onSaved(); onClose() }}>
    <form onSubmit={submit}><label>Tên chuyên khoa<input required maxLength={100} value={name} disabled={busy || Boolean(saved)} onChange={e => setName(e.target.value)} /></label>
      <label>Mô tả<textarea maxLength={2000} value={description} disabled={busy || Boolean(saved)} onChange={e => setDescription(e.target.value)} rows={5} /></label><small>{description.length}/2000 ký tự</small>
      <p>Slug {specialty || saved ? 'hiện tại' : 'dự kiến'}: <code>{saved?.slug || specialty?.slug || slugPreview(name) || '—'}</code></p>
      {!specialty && !saved && <p className="hint">Slug chính thức do Backend quyết định.</p>}
      <label>Ảnh chuyên khoa (không bắt buộc)<input type="file" accept=".jpg,.jpeg,.png,.webp" disabled={busy} onChange={select} /></label>
      {preview && <img className="specialty-image" src={preview} alt="Ảnh xem trước" />}
      {error && <p role="alert">{error}</p>}<button disabled={busy}>{busy ? 'Đang lưu…' : saved ? 'Thử lại tải ảnh' : 'Lưu chuyên khoa'}</button>
    </form>
    {saved && <button disabled={busy} onClick={() => { onClose(); navigate('/admin/specialties/' + saved.id) }}>Mở chuyên khoa đã lưu</button>}
  </Modal>
}

