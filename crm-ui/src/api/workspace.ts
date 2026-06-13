import axios from 'axios';
import type { WorkspaceConfig } from '../types/workspace';

const http = axios.create({ baseURL: '/api' });

export const workspaceApi = {
  get(): Promise<WorkspaceConfig> {
    return http.get('/workspace').then(r => r.data);
  },
  save(config: WorkspaceConfig): Promise<WorkspaceConfig> {
    return http.put('/workspace', config).then(r => r.data);
  },
};
