import { ArrowLeft, Compass, ShieldAlert } from 'lucide-react';
import { Link } from 'react-router-dom';

export function Unauthorized() { return <div className="center-state"><span className="center-state-icon"><ShieldAlert size={34} /></span><div className="eyebrow">ACCESS RESTRICTED</div><h1>This area isn’t available to your account.</h1><p>Your current role does not have permission to view this page.</p><Link className="button button-primary" to="/dashboard"><ArrowLeft size={16} /> Return to overview</Link></div>; }
export function NotFound() { return <div className="center-state"><span className="center-state-icon"><Compass size={34} /></span><div className="eyebrow">404 · PAGE NOT FOUND</div><h1>We can’t find that page.</h1><p>The link may be out of date, or the page may have moved.</p><Link className="button button-primary" to="/dashboard"><ArrowLeft size={16} /> Back to SkillForge</Link></div>; }
