import { useEffect, useState } from 'react'
import { avatarUrl } from '../../services/userService.js'
export default function AvatarUploader({ profile, onUpload, onRemove }) {
  const [failedImage, setFailedImage] = useState(null)
  const [file, setFile] = useState(null), [preview, setPreview] = useState(''), [busy, setBusy] = useState(false), [error, setError] = useState('')
  useEffect(() => () => { if (preview) URL.revokeObjectURL(preview) }, [preview])
  async function run(action) { if (busy) return; setBusy(true); setError(''); try { await action(); setFile(null); setPreview('') } catch (e) { setError(e.message) } finally { setBusy(false) } }
  function select(e) {
    const value = e.target.files[0]; setError('')
    if (value && (!/\.(jpe?g|png|webp)$/i.test(value.name) || value.size > 5 * 1024 * 1024 || !value.size)) { setFile(null); setPreview(''); setError('Chọn ảnh JPG, PNG, WEBP tối đa 5 MB.'); e.target.value = ''; return }
    setFile(value || null)
    setPreview(value ? URL.createObjectURL(value) : '')
  }
  return <section><h2>Ảnh đại diện</h2>{(preview || avatarUrl(profile.avatarUrl)) && failedImage !== (preview || avatarUrl(profile.avatarUrl)) ? <img className="avatar large" src={preview || avatarUrl(profile.avatarUrl)} alt="Ảnh đại diện" onError={() => setFailedImage(preview || avatarUrl(profile.avatarUrl))} /> : <span className="avatar large" role="img" aria-label="Ảnh đại diện mặc định">{profile.fullName[0]}</span>}
    <p>Ảnh công khai với người biết URL. Không tải nội dung riêng tư. Tối đa 5 MB.</p>
    <input aria-label="Chọn ảnh đại diện" type="file" accept=".jpg,.jpeg,.png,.webp" disabled={busy} onChange={select} />
    <button disabled={busy || !file} onClick={() => run(() => onUpload(file))}>Tải ảnh lên</button>
    <button disabled={busy || !profile.avatarUrl} onClick={() => run(onRemove)}>Xóa ảnh</button>{error && <p role="alert">{error}</p>}</section>
}

