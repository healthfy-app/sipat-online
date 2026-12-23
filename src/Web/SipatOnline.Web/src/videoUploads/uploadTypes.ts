import type { PlatformCourseVideo } from '@/api';

export type UploadStatus =
  | 'waiting' | 'preparing' | 'uploading' | 'finishing' | 'retrying' | 'offline'
  | 'paused' | 'done' | 'failed' | 'canceled';

export interface UploadItem {
  id: string;
  key: string;
  file: File;
  title: string;
  courseId?: string;
  /** Where the page that sent it wants it (a day of the training being built); the queue only carries it. */
  tag?: string;
  status: UploadStatus;
  sentBytes: number;
  totalBytes: number;
  /** Bytes per second, smoothed; 0 when nothing is moving. */
  speed: number;
  error?: string;
  /** Continued from an upload that a reload or a lost connection had interrupted. */
  resumed: boolean;
  video?: PlatformCourseVideo;
  /** The id the library knows it by while it is sent, so this browser does not show it twice. */
  videoId?: string;
}

/** An upload a previous visit left unfinished: the file has to be picked again to resume it. */
export interface InterruptedUpload {
  key: string;
  fileName: string;
  title: string;
  sizeBytes: number;
  savedAt: number;
}

export interface UploadQueueState {
  items: UploadItem[];
  interrupted: InterruptedUpload[];
  online: boolean;
}
