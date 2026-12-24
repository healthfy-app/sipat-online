import { useSyncExternalStore } from 'react';
import { syncSideEffects } from './uploadTabGuards';
import type { UploadItem, UploadQueueState } from './uploadTypes';

// The queue's state lives outside React: the uploads go on while the operator uses the rest of the portal.

let state: UploadQueueState = { items: [], interrupted: [], online: typeof navigator === 'undefined' || navigator.onLine !== false };
const listeners = new Set<() => void>();
const completedListeners = new Set<(item: UploadItem) => void>();

function emit() {
  for (const listener of listeners) listener();
  syncSideEffects(state.items);
}

export function setState(next: Partial<UploadQueueState>) {
  state = { ...state, ...next };
  emit();
}

export function update(id: string, change: Partial<UploadItem>) {
  state = { ...state, items: state.items.map((item) => (item.id === id ? { ...item, ...change } : item)) };
  emit();
}

export function find(id: string) {
  return state.items.find((item) => item.id === id);
}

export function subscribeUploads(listener: () => void) {
  listeners.add(listener);
  return () => { listeners.delete(listener); };
}

export function getUploadsSnapshot() {
  return state;
}

export function useUploadQueue(): UploadQueueState {
  return useSyncExternalStore(subscribeUploads, getUploadsSnapshot, getUploadsSnapshot);
}

/** Called once per video that reached the catalog, wherever the operator is. */
export function onVideoUploaded(listener: (item: UploadItem) => void) {
  completedListeners.add(listener);
  return () => { completedListeners.delete(listener); };
}

export function announceUploaded(item: UploadItem) {
  for (const listener of completedListeners) listener(item);
}
