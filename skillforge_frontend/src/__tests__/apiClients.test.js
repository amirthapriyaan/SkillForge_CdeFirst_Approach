import api from '../api/http';
import { authApi } from '../api/authApi';
import { courseApi } from '../api/courseApi';
import { categoryApi } from '../api/categoryApi';
import { adminApi } from '../api/adminApi';

jest.mock('../api/http', () => ({ __esModule: true, default: { get: jest.fn(), post: jest.fn(), put: jest.fn(), delete: jest.fn() } }));

describe('API client contract', () => {
  beforeEach(() => jest.clearAllMocks());
  test('posts login credentials and returns response data', async () => { api.post.mockResolvedValue({ data: { accessToken: 'jwt', user: { role: 'Student' } } }); await expect(authApi.login({ email: 'a@b.com', password: 'secret' })).resolves.toMatchObject({ accessToken: 'jwt' }); expect(api.post).toHaveBeenCalledWith('/auth/login', { email: 'a@b.com', password: 'secret' }); });
  test('posts registration payload', async () => { api.post.mockResolvedValue({ data: { userId: 2 } }); const payload = { designation: 'Student', email: 'x.student@skillforge.edu.com' }; await authApi.register(payload); expect(api.post).toHaveBeenCalledWith('/auth/register', payload); });
  test('loads current user', async () => { api.get.mockResolvedValue({ data: { userId: 1, role: 'Admin' } }); await expect(authApi.me()).resolves.toMatchObject({ role: 'Admin' }); expect(api.get).toHaveBeenCalledWith('/auth/me'); });
  test('requests paged courses with normalized filters', async () => { api.get.mockResolvedValue({ data: { items: [] } }); await courseApi.list({ pageNumber: 2, pageSize: 9, search: ' Java ', categoryId: '3' }); expect(api.get).toHaveBeenCalledWith('/courses', { params: { pageNumber: 2, pageSize: 9, search: 'Java', categoryId: 3 } }); });
  test('requests courses without optional empty filters', async () => { api.get.mockResolvedValue({ data: { items: [] } }); await courseApi.list(); expect(api.get).toHaveBeenCalledWith('/courses', { params: { pageNumber: 1, pageSize: 9 } }); });
  test('loads one course', async () => { api.get.mockResolvedValue({ data: { courseId: 7 } }); await courseApi.get(7); expect(api.get).toHaveBeenCalledWith('/courses/7'); });
  test('creates a course', async () => { api.post.mockResolvedValue({ data: { courseId: 8 } }); const payload = { title: 'Java', categoryId: 1 }; await courseApi.create(payload); expect(api.post).toHaveBeenCalledWith('/courses', payload); });
  test('updates a course', async () => { api.put.mockResolvedValue({ data: { courseId: 8 } }); const payload = { title: 'Java Advanced', courseStatus: 'Published' }; await courseApi.update(8, payload); expect(api.put).toHaveBeenCalledWith('/courses/8', payload); });
  test('deletes a course', async () => { api.delete.mockResolvedValue({}); await courseApi.remove(8); expect(api.delete).toHaveBeenCalledWith('/courses/8'); });
  test('loads categories', async () => { api.get.mockResolvedValue({ data: [{ categoryId: 1 }] }); await expect(categoryApi.list()).resolves.toHaveLength(1); expect(api.get).toHaveBeenCalledWith('/categories'); });
  test('loads pending teacher applications', async () => { api.get.mockResolvedValue({ data: [] }); await adminApi.pendingTeachers(); expect(api.get).toHaveBeenCalledWith('/admin/teachers/pending'); });
  test('approves a teacher with review notes', async () => { api.put.mockResolvedValue({}); await adminApi.approveTeacher(12, 'Reviewed'); expect(api.put).toHaveBeenCalledWith('/admin/teachers/12/approve', { reviewNotes: 'Reviewed' }); });
  test('rejects a teacher with review notes', async () => { api.put.mockResolvedValue({}); await adminApi.rejectTeacher(12, 'Incomplete credentials'); expect(api.put).toHaveBeenCalledWith('/admin/teachers/12/reject', { reviewNotes: 'Incomplete credentials' }); });
  test('propagates API failures for friendly presentation', async () => { const failure = { response: { status: 401 } }; api.post.mockRejectedValue(failure); await expect(authApi.login({})).rejects.toBe(failure); });
});
