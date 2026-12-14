import { requestJson } from './http';

/** A super user: an account of the operation, of no company, that reaches all of them. */
export interface PlatformOperator {
  id: string;
  loginIdentifier: string;
  displayName: string;
  isActive: boolean;
  createdAt: string;
}

export function listPlatformOperators(): Promise<PlatformOperator[]> {
  return requestJson<PlatformOperator[]>('/api/platform/operators');
}

export function createPlatformOperator(data: { loginIdentifier: string; displayName: string; initialPassword: string }): Promise<PlatformOperator> {
  return requestJson<PlatformOperator>('/api/platform/operators', { method: 'POST', body: JSON.stringify(data) });
}
