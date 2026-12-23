import { uploadsKey as storageKey } from './uploadsKey';

// what this browser remembers of the uploads not finished, to resume them after a reload

/** The bucket drops unfinished multipart uploads after a day (lifecycle rule on uploads/). */
const resumeWindowMs = 20 * 60 * 60 * 1000;

export interface SavedUpload {
  videoId: string;
  uploadId: string;
  partSizeBytes: number;
  partCount: number;
  maxPartsPerRequest: number;
  fileName: string;
  title: string;
  courseId?: string;
  sizeBytes: number;
  savedAt: number;
}

export function readSaved(): Record<string, SavedUpload> {
  try {
    const raw = window.localStorage.getItem(storageKey);
    const all = raw ? (JSON.parse(raw) as Record<string, SavedUpload>) : {};
    const now = Date.now();
    return Object.fromEntries(Object.entries(all).filter(([, saved]) => now - saved.savedAt < resumeWindowMs));
  } catch {
    return {};
  }
}

export function writeSaved(all: Record<string, SavedUpload>) {
  try {
    if (Object.keys(all).length === 0) window.localStorage.removeItem(storageKey);
    else window.localStorage.setItem(storageKey, JSON.stringify(all));
  } catch {
    // private window or full storage: the upload still works, it just cannot resume after a reload
  }
}

export function saveUpload(key: string, saved: SavedUpload) {
  writeSaved({ ...readSaved(), [key]: saved });
}
