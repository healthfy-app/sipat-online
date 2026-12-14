/**
 * How the quote leaves the page. "Baixar o PDF" saves the file. "Receber por e-mail" saves nothing here:
 * SIPAT Online draws the same PDF (QuotePdf.cs in src/Modules/Tenancy) and sends it attached to the buyer's own address
 * (register.ts), for the buyer to forward.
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
