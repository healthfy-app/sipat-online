import { base64Of } from '@/lib/base64';

export const readAsBase64 = (file: File, failure: string): Promise<string> => base64Of(file).catch(() => { throw new Error(failure); });
