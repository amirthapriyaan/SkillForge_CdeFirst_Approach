import api from './http';

export const courseApi = {
  async list({ pageNumber = 1, pageSize = 9, search = '', categoryId = '' } = {}) {
    const params = { pageNumber, pageSize };
    if (search.trim()) params.search = search.trim();
    if (categoryId) params.categoryId = Number(categoryId);
    const { data } = await api.get('/courses', { params });
    return data;
  },
  async get(id) {
    const { data } = await api.get(`/courses/${id}`);
    return data;
  },
  async create(payload) {
    const { data } = await api.post('/courses', payload);
    return data;
  },
  async update(id, payload) {
    const { data } = await api.put(`/courses/${id}`, payload);
    return data;
  },
  async remove(id) {
    await api.delete(`/courses/${id}`);
  },
};
