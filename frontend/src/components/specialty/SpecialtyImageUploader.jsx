import { useEffect, useRef, useState } from 'react'
import { specialtyService } from '../../services/specialtyService.js'
import { SpecialtyImage } from './SpecialtyCard.jsx'
import ConfirmDialog from '../common/ConfirmDialog.jsx'
export default function SpecialtyImageUploader({ specialty, onSaved }) {
  const [file, setFile] = useState(null), [preview, setPreview] = useState(''), [error, setError] = useState(''), [busy, setBusy] = useState(false), [confirm, setConfirm] = useState(false)
  const submitting = useRef(false)
  useEffect(() => () => { if (preview) URL.revokeObjectURL(preview) }, [preview])
  function select(e) {
    const value = e.target.files[0]; setError('')
    if (value && (!/\.(jpe?g|png|webp)$/i.test(value.name) || value.size > 5242880 || !value.size)) { setError('Chọn JPG, PNG, WEBP tối đa 5 MB.'); setFile(null); setPreview(''); e.target.value = ''; return }
    setFile(value || null); setPreview(value ? URL.createObjectURL(value) : '')
  }
  async function run(remove = false) {
    if (submitting.current) return
    submitting.current = true; setBusy(true); setError('')
    try {
      if (remove) await specialtyService.removeImage(specialty.id)
      else await specialtyService.uploadImage(specialty.id, file)
      setFile(null); setPreview(''); setConfirm(false); onSaved()
    } catch (e) { setError(e.message) } finally { submitting.current = false; setBusy(false) }
  }
  return <section><h2>Hình ảnh chuyên khoa</h2>{preview ? <img className="specialty-image" src={preview} alt="Ảnh xem trước" /> : <SpecialtyImage specialty={specialty} />}
    <p>Ảnh công khai, tối đa 5 MB. Đầu ra tối đa 1200×800, giữ tỷ lệ gốc.</p>
    <input aria-label="Chọn ảnh chuyên khoa" type="file" accept=".jpg,.jpeg,.png,.webp" onChange={select} disabled={busy} />
    <button disabled={busy || !file} onClick={() => run()}>Tải ảnh chuyên khoa</button>
    <button disabled={busy || !specialty.imageUrl} onClick={() => setConfirm(true)}>Xóa ảnh chuyên khoa</button>
    {error && !confirm && <p role="alert">{error}</p>}
    {confirm && <ConfirmDialog title="Xóa hình ảnh" busy={busy} error={error} onClose={() => setConfirm(false)} onConfirm={() => run(true)}>Hình ảnh hiện tại sẽ bị gỡ khỏi chuyên khoa. Thông tin chuyên khoa vẫn được giữ lại.</ConfirmDialog>}
  </section>
}

