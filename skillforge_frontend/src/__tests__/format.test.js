import { formatDate, getCoursePalette, initials } from '../utils/format';

describe('presentation helpers', () => {
  test('creates initials from first and last name', () => expect(initials('Arun Kumar')).toBe('AK'));
  test('handles extra whitespace', () => expect(initials('  Dr.   Kavitha Subramanian ')).toBe('KS'));
  test('uses fallback initials for empty names', () => expect(initials('')).toBe('SF'));
  test('formats a valid date', () => expect(formatDate('2026-12-05')).toMatch(/2026/));
  test('returns a dash for invalid date', () => expect(formatDate('not-a-date')).toBe('—'));
  test('returns a stable course palette', () => expect(getCoursePalette(12)).toBe(getCoursePalette(12)));
  test('handles missing course id', () => expect(['fern', 'mint', 'sage', 'citrus', 'ocean']).toContain(getCoursePalette(undefined)));
});
