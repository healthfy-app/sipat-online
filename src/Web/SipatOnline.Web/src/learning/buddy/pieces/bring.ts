import { insist } from '@/lib/insist';

/** The bytes of a file of the character. The network is asked again when it fails; a server that says there is no such file is not. */
export async function bring(address: string): Promise<ArrayBuffer> {
  const bytes = await insist(async () => {
    const response = await fetch(address);
    if (response.status === 404) return null;
    if (!response.ok) throw new Error(`${address}: ${response.status}`);
    return response.arrayBuffer();
  });
  if (!bytes) throw new Error(`${address}: there is no such file.`);
  return bytes;
}
