import {request} from './client';
import type {Block} from '../types';

export type WordRequest = {text: string; blocks: Block[] | null};

export const exportApi = {
  async word(document: WordRequest): Promise<Blob> {
    return (await request('/api/export', document)).blob();
  },
};
