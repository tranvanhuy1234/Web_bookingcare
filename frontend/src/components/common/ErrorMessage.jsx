export default function ErrorMessage({ children }) { return children ? <div className="alert error" role="alert">{children}</div> : null }
