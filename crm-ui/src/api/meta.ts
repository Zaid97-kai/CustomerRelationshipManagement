import client from './client';
import type { ApiEntity, CreateEntityPayload, CreateFieldPayload } from '../types/api';

export const metaApi = {
  /** GET /api/meta */
  getAll(includeSystem = true) {
    return client
      .get<ApiEntity[]>('/meta', { params: { includeSystem } })
      .then(r => r.data);
  },

  /** GET /api/meta/:name */
  get(name: string) {
    return client.get<ApiEntity>(`/meta/${name}`).then(r => r.data);
  },

  /** POST /api/meta */
  create(payload: CreateEntityPayload) {
    return client.post<ApiEntity>('/meta', payload).then(r => r.data);
  },

  /** PUT /api/meta/:name */
  update(name: string, payload: Partial<CreateEntityPayload>) {
    return client.put<ApiEntity>(`/meta/${name}`, payload).then(r => r.data);
  },

  /** DELETE /api/meta/:name */
  delete(name: string) {
    return client.delete(`/meta/${name}`);
  },

  /** POST /api/meta/:name/fields */
  addField(entityName: string, field: CreateFieldPayload) {
    return client
      .post<ApiEntity>(`/meta/${entityName}/fields`, field)
      .then(r => r.data);
  },

  /** DELETE /api/meta/:name/fields/:fieldId */
  removeField(entityName: string, fieldId: string) {
    return client.delete(`/meta/${entityName}/fields/${fieldId}`);
  },
};
