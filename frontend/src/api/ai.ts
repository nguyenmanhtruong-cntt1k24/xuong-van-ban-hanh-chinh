import {api} from './client';

export type AIConnection = {provider: string; model: string; key: string};
export type AIMode = 'generate' | 'review';
export type AIRequest = AIConnection & {mode: AIMode; prompt: string};

export const aiApi = {
  complete(input: AIRequest): Promise<{text: string}> {
    return api('/api/ai', input);
  },
};
