import { getApiError } from '../utils/errors';

describe('friendly API error mapping', () => {
  test('handles network failures without exposing technical details', () => expect(getApiError({ code: 'ERR_NETWORK' })).toMatch(/cannot connect to SkillForge/i));
  test('handles timeouts', () => expect(getApiError({ code: 'ECONNABORTED' })).toMatch(/too long/i));
  test('does not expose SQL or stack trace details for server errors', () => expect(getApiError({ response: { status: 500, data: { title: 'SqlException', detail: 'SQL Server PSILENL151 stack trace' } } })).toMatch(/temporary problem/i));
  test('explains invalid credentials', () => expect(getApiError({ response: { status: 401, data: { title: 'Invalid credentials' } } })).toMatch(/email address or password/i));
  test('explains Student email convention', () => expect(getApiError({ response: { status: 400, data: { title: 'SkillForge student email required' } } })).toMatch(/name.student@skillforge.edu.com/i));
  test('explains Teacher email convention', () => expect(getApiError({ response: { status: 400, data: { title: 'SkillForge teacher email required' } } })).toMatch(/name.teacher@skillforge.edu.com/i));
  test('explains teacher approval pending', () => expect(getApiError({ response: { status: 403, data: { title: 'Teacher approval required' } } })).toMatch(/awaiting review/i));
  test('maps email conflict code', () => expect(getApiError({ response: { status: 409, data: { code: 'EMAIL_ALREADY_REGISTERED' } } })).toMatch(/already exists/i));
  test('maps duplicate course code code', () => expect(getApiError({ response: { status: 409, data: { code: 'COURSE_CODE_ALREADY_EXISTS' } } })).toMatch(/different code/i));
  test('maps 400 validation fields to human language', () => expect(getApiError({ response: { status: 400, data: { errors: { courseCode: ['Required'] } } } })).toMatch(/course code/i));
  test('maps multiple validation fields', () => expect(getApiError({ response: { status: 400, data: { errors: { title: ['Required'], categoryId: ['Required'] } } } })).toMatch(/course title, category/i));
  test('maps authorization failures', () => expect(getApiError({ response: { status: 403, data: {} } })).toMatch(/do not have permission/i));
  test('maps missing records', () => expect(getApiError({ response: { status: 404, data: {} } })).toMatch(/could not find/i));
  test('maps conflict', () => expect(getApiError({ response: { status: 409, data: {} } })).toMatch(/conflicts/i));
  test('maps throttling', () => expect(getApiError({ response: { status: 429, data: {} } })).toMatch(/wait a moment/i));
  test('uses fallback for unknown status', () => expect(getApiError({ response: { status: 418, data: {} } }, 'Custom message')).toBe('Custom message'));
});
