import { maxVideoBytes } from '@/courseEditor/courseFormat';

const acceptedTypes = new Set(['video/mp4', 'video/webm']);

export function fileKey(file: File) {
  return `${file.name}:${file.size}:${file.lastModified}`;
}

export function titleFromFileName(name: string): string {
  const base = name.replace(/\.[^.]+$/, '').replace(/[_-]+/g, ' ').replace(/\s+/g, ' ').trim();
  return base ? base.charAt(0).toLocaleUpperCase('pt-BR') + base.slice(1) : '';
}

function videoType(file: File): string {
  if (acceptedTypes.has(file.type)) return file.type;
  // some systems give no type for .mp4/.webm picked or dropped from a folder
  if (/\.mp4$/i.test(file.name)) return 'video/mp4';
  if (/\.webm$/i.test(file.name)) return 'video/webm';
  return '';
}

/** Why a file cannot be sent, before anything goes out; null when it can. */
export function checkVideoFile(file: File): string | null {
  if (!videoType(file)) return 'Formato não aceito. Envie MP4 ou WebM.';
  if (file.size < 1) return 'O arquivo está vazio.';
  if (file.size > maxVideoBytes) return 'O arquivo passa do limite de 2 GB.';
  return null;
}

export function typedFile(file: File): File {
  const type = videoType(file);
  return file.type === type ? file : new File([file], file.name, { type, lastModified: file.lastModified });
}

export function readVideoDuration(file: File): Promise<number | null> {
  return new Promise((resolve) => {
    if (typeof URL.createObjectURL !== 'function' || typeof document === 'undefined') { resolve(null); return; }
    const url = URL.createObjectURL(file);
    const video = document.createElement('video');
    let settled = false;
    const done = (value: number | null) => {
      if (settled) return;
      settled = true;
      URL.revokeObjectURL(url);
      video.removeAttribute('src');
      resolve(value);
    };
    video.preload = 'metadata';
    video.muted = true;
    video.onloadedmetadata = () => done(Number.isFinite(video.duration) && video.duration > 0 ? video.duration : null);
    video.onerror = () => done(null);
    window.setTimeout(() => done(null), 8000);
    video.src = url;
  });
}
