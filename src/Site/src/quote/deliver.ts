/**
 * How the quote leaves the page. "Baixar" saves the PDF. "Enviar por e-mail" hands it to the phone's own apps when the
 * device shares files (the mail app gets it attached); on a computer it saves the PDF and opens the e-mail program with
 * the message written, for the buyer to attach it. The site sends nothing to the buyer; SIPAT Online gets a copy (register.ts).
 */

/** Saves a file with the browser's download. */
export function save(file: File) {
  const url = URL.createObjectURL(file);
  const link = document.createElement('a');
  link.href = url;
  link.download = file.name;
  document.body.append(link);
  link.click();
  link.remove();
  setTimeout(() => URL.revokeObjectURL(url), 60_000);
}

/** Whether the file goes to the device's apps: a touch screen that shares files, as a phone does with its mail app. */
const sharesFiles = (file: File) => window.matchMedia('(pointer: coarse)').matches && !!navigator.canShare?.({ files: [file] });

export type Sent = 'shared' | 'mail' | 'cancelled';

export async function send(file: File, subject: string, body: string): Promise<Sent> {
  if (sharesFiles(file)) {
    try {
      await navigator.share({ files: [file], title: subject, text: body });
      return 'shared';
    } catch (error) {
      if (error instanceof DOMException && error.name === 'AbortError') return 'cancelled';
      // the share sheet said no (the click was too long ago, say): the computer's way below still works
    }
  }
  save(file);
  window.location.href = `mailto:?subject=${encodeURIComponent(subject)}&body=${encodeURIComponent(body)}`;
  return 'mail';
}
