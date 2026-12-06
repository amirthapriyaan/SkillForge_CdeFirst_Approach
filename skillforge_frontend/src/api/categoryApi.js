import api from './http';

export const categoryApi = {
  async list() {
    const { data } = await api.get('/categories');
    return data;
  },
};
