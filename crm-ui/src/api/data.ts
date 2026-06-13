import client from './client';
import type { PagedResponse, InsertResponse, UpdateResponse } from '../types/api';

export const dataApi = {
  /** GET /api/data/:entity */
  getAll(
    entityName: string,
    params?: { page?: number; pageSize?: number; orderBy?: string; search?: string },
  ) {
    return client
      .get<PagedResponse<Record<string, unknown>>>(`/data/${entityName}`, { params })
      .then(r => r.data);
  },

  /** POST /api/data/:entity/query */
  query(
    entityName: string,
    body: { page: number; pageSize: number; filters?: Record<string, unknown>; orderBy?: string },
  ) {
    return client
      .post<PagedResponse<Record<string, unknown>>>(`/data/${entityName}/query`, body)
      .then(r => r.data);
  },

  /** GET /api/data/:entity/:id */
  getById(entityName: string, id: string) {
    return client
      .get<Record<string, unknown>>(`/data/${entityName}/${id}`)
      .then(r => r.data);
  },

  /** POST /api/data/:entity */
  create(entityName: string, data: Record<string, unknown>) {
    return client
      .post<InsertResponse>(`/data/${entityName}`, data)
      .then(r => r.data);
  },

  /** PUT /api/data/:entity/:id */
  update(entityName: string, id: string, data: Record<string, unknown>) {
    return client
      .put<UpdateResponse>(`/data/${entityName}/${id}`, data)
      .then(r => r.data);
  },

  /** DELETE /api/data/:entity/:id */
  delete(entityName: string, id: string, hardDelete = false) {
    return client
      .delete(`/data/${entityName}/${id}`, { params: { hardDelete } })
      .then(r => r.data);
  },

  /** GET /api/data/:entity/count */
  count(entityName: string) {
    return client
      .get<{ count: number }>(`/data/${entityName}/count`)
      .then(r => r.data.count);
  },
};
