export function initials(name = '') {
  const ignored = new Set(['dr.', 'mr.', 'mrs.', 'ms.', 'prof.', 'sir']);
  const parts = name.trim().split(/\s+/).filter(Boolean).filter((part) => !ignored.has(part.toLowerCase()));
  return parts.slice(0, 2).map((part) => part[0].toUpperCase()).join('') || 'SF';
}

export function formatDate(value, options = { day: 'numeric', month: 'short', year: 'numeric' }) {
  if (!value) return '—';
  const date = new Date(value);
  if (Number.isNaN(date.getTime())) return '—';
  return new Intl.DateTimeFormat('en-IN', options).format(date);
}

export function getCoursePalette(id) {
  return ['fern', 'mint', 'sage', 'citrus', 'ocean'][Math.abs(Number(id) || 0) % 5];
}
