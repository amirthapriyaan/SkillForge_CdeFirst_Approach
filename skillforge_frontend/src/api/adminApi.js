import api from './http';

export const adminApi = {
  async pendingTeachers() {
    const { data } = await api.get('/admin/teachers/pending');
    return data;
  },
  async approveTeacher(id, reviewNotes = '') {
    await api.put(`/admin/teachers/${id}/approve`, { reviewNotes });
  },
  async rejectTeacher(id, reviewNotes = '') {
    await api.put(`/admin/teachers/${id}/reject`, { reviewNotes });
  },
};
