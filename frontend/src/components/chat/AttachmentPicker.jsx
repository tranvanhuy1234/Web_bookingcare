import { attachmentError } from '../../utils/messageUtils.js'
export default function AttachmentPicker({ pickerRef, file, onChoose, onError }) {
  return <><label className="attachment-picker">Chọn một ảnh hoặc tài liệu<input ref={pickerRef} type="file" accept=".jpg,.jpeg,.png,.webp,.txt,.docx,.xlsx" onChange={e => {
    const chosen = e.target.files?.[0], issue = attachmentError(chosen)
    onError(issue); onChoose(issue ? null : chosen)
  }} /></label>{file && <p>{file.name} · {(file.size / 1024).toFixed(1)} KB <button type="button" onClick={() => { onChoose(null); if (pickerRef.current) pickerRef.current.value = '' }}>Bỏ tệp</button></p>}</>
}
