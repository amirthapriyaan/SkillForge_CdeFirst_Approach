import { AlertCircle, BookOpen, LoaderCircle, RefreshCw, SearchX } from 'lucide-react';

export function PageLoader({ label = 'Getting your workspace ready…' }) {
  return <div className="page-loader" role="status" aria-live="polite"><LoaderCircle className="spin" size={24} /><span>{label}</span></div>;
}

export function ErrorState({ message = 'Please try again in a moment.', onRetry }) {
  return <section className="state-card error-state" role="alert"><span className="state-icon"><AlertCircle size={22} /></span><h3>We hit a small snag</h3><p>{message}</p>{onRetry && <button className="button button-secondary" onClick={onRetry} type="button"><RefreshCw size={16} /> Try again</button>}</section>;
}

export function EmptyState({ title = 'Nothing here yet', message = 'There are no records to show right now.', action }) {
  return <section className="state-card empty-state"><span className="state-icon"><SearchX size={22} /></span><h3>{title}</h3><p>{message}</p>{action}</section>;
}

export function InlineNotice({ children, tone = 'info' }) {
  return <div className={`notice notice-${tone}`} role={tone === 'error' ? 'alert' : 'status'}>{children}</div>;
}

export function SectionHeading({ eyebrow, title, description, action }) {
  return <div className="section-heading"><div><div className="eyebrow">{eyebrow}</div><h1>{title}</h1>{description && <p>{description}</p>}</div>{action && <div className="heading-action">{action}</div>}</div>;
}

export function LoadingButton({ loading, children, ...props }) {
  return <button {...props} disabled={loading || props.disabled}>{loading ? <><LoaderCircle className="spin" size={16} /> Please wait…</> : children}</button>;
}
