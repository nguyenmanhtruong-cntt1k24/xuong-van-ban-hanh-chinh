import {api} from './client';
import type {Snapshot} from '../types';

export const dataApi = {
  snapshot(): Promise<Snapshot> {
    return api('/api/data');
  },
  saveState(key: string, value: unknown): Promise<{saved: boolean}> {
    return api('/api/data', {key, value});
  },
};
