import { abortChunkedUpload } from '@/api';
import { readSaved, writeSaved } from './savedUploads';
import { getUploadsSnapshot, setState } from './uploadStore';

/** The uploads a previous visit left unfinished, as the page lists them. */
export function forgetUpload(key: string) {
  const all = readSaved();
  if (key in all) {
    delete all[key];
    writeSaved(all);
  }
  if (getUploadsSnapshot().interrupted.some((entry) => entry.key === key)) {
    setState({ interrupted: getUploadsSnapshot().interrupted.filter((entry) => entry.key !== key) });
  }
}

export function loadInterrupted() {
  const all = readSaved();
  writeSaved(all); // drops the expired ones
  setState({
    interrupted: Object.entries(all).map(([key, saved]) => ({
      key, fileName: saved.fileName, title: saved.title, sizeBytes: saved.sizeBytes, savedAt: saved.savedAt,
    })),
  });
}

/** Gives up an interrupted upload: its parts are dropped from the bucket. */
export function discardInterrupted(key: string) {
  const saved = readSaved()[key];
  forgetUpload(key);
  if (saved) void abortChunkedUpload(saved.videoId, saved.uploadId).catch(() => undefined);
}

export function discardAllInterrupted() {
  for (const entry of getUploadsSnapshot().interrupted) discardInterrupted(entry.key);
}
