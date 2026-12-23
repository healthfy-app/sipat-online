import type { UploadStatus } from './uploadTypes';

/** Still has work to do (paused counts: it is not finished). */
export function isActive(status: UploadStatus) {
  return status !== 'done' && status !== 'failed' && status !== 'canceled';
}

export function isMoving(status: UploadStatus) {
  return status === 'preparing' || status === 'uploading' || status === 'finishing' || status === 'retrying' || status === 'offline';
}
