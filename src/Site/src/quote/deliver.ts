/**
 * How the quote leaves the page. "Baixar o PDF" saves the file. "Receber por e-mail" saves it too and has SIPAT Online
 * send the quote to the buyer's own address (register.ts), as a page with the look of the site's other e-mails, for the
 * buyer to forward. The site no longer opens the buyer's mail program: a draft there is plain text and takes no attachment.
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
