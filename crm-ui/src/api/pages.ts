import axios from 'axios';
import type { PageSchema } from '../types/pageSchema';

const http = axios.create({ baseURL: '/api' });

export interface PageSchemaMeta {
  id: string;
  entityName: string;
  name: string;
  title: string;
  updatedAt: string;
}

export const pagesApi = {
  list(entityName?: string): Promise<PageSchemaMeta[]> {
    return http.get('/pages', { params: entityName ? { entityName } : undefined })
      .then(r => r.data);
  },

  get(id: string): Promise<PageSchema> {
    return http.get(`/pages/${id}`).then(r => r.data);
  },

  /** Creates or updates depending on whether schema.id is set. */
  save(schema: PageSchema): Promise<PageSchema> {
    if (schema.id) {
      return http.put(`/pages/${schema.id}`, schema).then(r => r.data);
    }
    return http.post('/pages', schema).then(r => r.data);
  },

  delete(id: string): Promise<void> {
    return http.delete(`/pages/${id}`).then(() => undefined);
  },
};
