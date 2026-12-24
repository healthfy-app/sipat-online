import { ApiError } from '@/api';
import { getErrorMessage } from '@/lib/errorMessage';

export class UploadGoneError extends Error {}
export class StoppedError extends Error {}

export function isRetryable(error: unknown) {
  // status 0: the connection dropped; 408, 429 and 5xx: the server or the bucket was busy
  if (error instanceof ApiError) return error.status === 0 || error.status === 408 || error.status === 429 || error.status >= 500;
  return error instanceof TypeError;
}

export function isUploadGone(error: unknown) {
  return error instanceof UploadGoneError
    || (error instanceof ApiError && error.status === 404 && error.code === 'learning.platform_course.upload_not_found');
}

/** The upload was already completed: its first answer was lost, and the video is in the catalog. Any other conflict, as no room left for it, is a refusal. */
export function isAlreadyCompleted(error: unknown) {
  return error instanceof ApiError && error.status === 409 && error.code === 'learning.platform_course.upload_already_completed';
}

export function failureMessage(error: unknown) {
  if (error instanceof ApiError && error.status === 401) return 'Sua sessão expirou. Entre de novo e toque em tentar de novo.';
  if (isRetryable(error)) return 'A conexão falhou várias vezes. Toque em tentar de novo: o envio continua de onde parou.';
  return getErrorMessage(error);
}
