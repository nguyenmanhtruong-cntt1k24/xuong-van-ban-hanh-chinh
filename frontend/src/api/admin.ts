import {api} from './client';
import type {AdminData, Template, User} from '../types';

export type TemplateVersion = {
  version: number; item: Template; active: boolean; deleted: boolean;
  at: string; actor: string; action: string;
};
export type UserInput = {
  username: string; name: string; password: string;
  role: User['role']; active: boolean;
};
export type SaveResult = {saved: boolean; inserted?: number; skipped?: number};
export type AdminOperation = () => Promise<SaveResult>;
export type Classification = 'tag' | 'unit';

function update(kind: string, fields: object = {}): Promise<SaveResult> {
  return api('/api/admin', {kind, ...fields});
}

export const adminApi = {
  snapshot: (): Promise<AdminData> => api('/api/admin'),
  history: (id: string): Promise<{versions: TemplateVersion[]}> => api('/api/admin', {kind: 'history', id}),
  exportContent: (): Promise<{bundle: unknown}> => api('/api/admin', {kind: 'export-content'}),
  importContent: (bundle: unknown) => update('import-content', {bundle}),
  createTemplate: (template: Template) => update('create-template', template),
  updateTemplate: (template: Template, expectedVersion?: number) => update('template', {...template, expectedVersion}),
  duplicateTemplate: (sourceId: string, id: string) => update('duplicate-template', {sourceId, id}),
  deleteTemplate: (id: string, expectedVersion?: number) => update('delete-template', {id, expectedVersion}),
  restoreTemplate: (id: string, expectedVersion?: number) => update('restore-template', {id, expectedVersion}),
  restoreVersion: (id: string, version: number, expectedVersion?: number) => update('restore-version', {id, version, expectedVersion}),
  createClassification: (kind: Classification, name: string) => update('create-' + kind, {name}),
  renameClassification: (kind: Classification, id: number, name: string) => update('rename-' + kind, {id, name}),
  deleteClassification: (kind: Classification, id: number) => update('delete-' + kind, {id}),
  mergeTags: (id: number, targetId: number) => update('merge-tag', {id, targetId}),
  createUser: (user: UserInput) => update('create-user', user),
  editUser: (id: number, user: UserInput) => update('edit-user', {id, ...user}),
  setUserActive: (id: number, role: User['role'], active: boolean) => update('user', {id, role, active}),
  deleteUser: (id: number) => update('delete-user', {id}),
};
