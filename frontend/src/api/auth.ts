import {api} from './client';
import type {User} from '../types';

export type Credentials = {username: string; password: string};
export type Registration = Credentials & {name: string};
type UserResponse = {user: User};
type Success = {ok: boolean};

export const authApi = {
  current(): Promise<UserResponse> {
    return api('/api/auth');
  },
  login(credentials: Credentials): Promise<UserResponse> {
    return api('/api/auth', {action: 'login', ...credentials});
  },
  register(registration: Registration): Promise<{message: string}> {
    return api('/api/auth', {action: 'register', ...registration});
  },
  logout(): Promise<Success> {
    return api('/api/auth', {action: 'logout'});
  },
  changePassword(currentPassword: string, password: string): Promise<Success> {
    return api('/api/auth', {action: 'password', currentPassword, password});
  },
  // The page can disappear before a normal request completes. Preserve the
  // existing keepalive behavior and omit account headers for this logout.
  async logoutOnPageExit(): Promise<void> {
    await fetch('/api/auth', {
      method: 'POST', credentials: 'same-origin', keepalive: true,
      headers: {'Content-Type': 'application/json'},
      body: JSON.stringify({action: 'logout'}),
    });
  },
};
