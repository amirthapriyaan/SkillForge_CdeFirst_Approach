import { AlertTriangle, X } from 'lucide-react';

export default function ConfirmDialog({ open, title, message, confirmLabel = 'Confirm', busy = false, onConfirm, onClose, danger = false }) {
  if (!open) return null;
  return <div className="dialog-backdrop" role="presentation" onMouseDown={(event) => { if (event.target === event.currentTarget && !busy) onClose(); }}><section className="dialog-card" role="dialog" aria-modal="true" aria-labelledby="dialog-title"><button className="icon-button dialog-close" onClick={onClose} aria-label="Close dialog" disabled={busy}><X size={18} /></button><span className={`dialog-icon ${danger ? 'dialog-icon-danger' : ''}`}><AlertTriangle size={22} /></span><h2 id="dialog-title">{title}</h2><p>{message}</p><div className="dialog-actions"><button className="button button-secondary" onClick={onClose} disabled={busy}>Cancel</button><button className={`button ${danger ? 'button-danger' : 'button-primary'}`} onClick={onConfirm} disabled={busy}>{busy ? 'Please wait…' : confirmLabel}</button></div></section></div>;
}
