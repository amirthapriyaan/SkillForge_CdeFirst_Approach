import { initials } from '../utils/format';

export default function Avatar({ name, size = 'md', tone = 'green' }) {
  return <span className={`avatar avatar-${size} avatar-${tone}`} aria-label={name || 'SkillForge user'}>{initials(name)}</span>;
}
