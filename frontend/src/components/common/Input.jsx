export default function Input({ label, error, ...props }) {
  return <label className="field" htmlFor={props.id}><span>{label}</span><input {...props} aria-invalid={Boolean(error)} />{error && <small role="alert">{error}</small>}</label>
}
