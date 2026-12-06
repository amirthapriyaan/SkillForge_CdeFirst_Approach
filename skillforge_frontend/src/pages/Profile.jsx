import { Mail, Phone, ShieldCheck, UserRound } from 'lucide-react';
import { useAuth } from '../auth/AuthContext';
import Avatar from '../components/Avatar';
import { formatDate } from '../utils/format';
import { SectionHeading } from '../components/Feedback';

export default function Profile() {
  const { user, role } = useAuth();
  return <div className="page-stack"><SectionHeading eyebrow="ACCOUNT SETTINGS" title="Your profile" description="Your account information and access details." /><section className="profile-hero panel"><Avatar name={user?.fullName} size="2xl" tone="mint" /><div><span className="eyebrow">SKILLFORGE MEMBER</span><h2>{user?.fullName}</h2><p>{user?.email}</p></div><span className="role-chip"><ShieldCheck size={15} /> {role}</span></section><section className="profile-grid"><ProfileField icon={UserRound} label="Full name" value={user?.fullName} /><ProfileField icon={Mail} label="Email address" value={user?.email} /><ProfileField icon={Phone} label="Phone number" value={user?.phoneNumber || 'Not provided'} /><ProfileField icon={ShieldCheck} label="Account status" value={user?.accountStatus || 'Active'} /><ProfileField icon={UserRound} label="Date of birth" value={formatDate(user?.dateOfBirth)} /><ProfileField icon={ShieldCheck} label="Teacher approval" value={user?.teacherApprovalStatus || (role === 'Teacher' ? 'Approved' : 'Not applicable')} /></section><p className="profile-note">Profile editing is not currently available through the SkillForge API. Contact your administrator if any account details need correction.</p></div>;
}
function ProfileField({ icon: Icon, label, value }) { return <article className="profile-field panel"><span className="profile-field-icon"><Icon size={18} /></span><div><small>{label}</small><strong>{value || '—'}</strong></div></article>; }
