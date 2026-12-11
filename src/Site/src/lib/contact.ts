/** The sales conversation of SIPAT Online on WhatsApp (VITE_WHATSAPP in .env), the same number the platform's upgrade buttons use. */
export const whatsapp = (text = 'Oi, quero saber mais sobre a SIPAT Online.') =>
  `${import.meta.env.VITE_WHATSAPP}&text=${encodeURIComponent(text)}`;

/** That number as people write it, "(11) 93226-4036": read from the address, so it has one place, the .env. */
export const whatsappNumber = (() => {
  const digits = (new URL(import.meta.env.VITE_WHATSAPP).searchParams.get('phone') ?? '').replace(/\D/g, '');
  const local = digits.startsWith('55') ? digits.slice(2) : digits;
  return local.length === 11 ? `(${local.slice(0, 2)}) ${local.slice(2, 7)}-${local.slice(7)}` : local;
})();

/** The e-mail of SIPAT Online (VITE_CONTACT_EMAIL in .env). */
export const contactEmail = import.meta.env.VITE_CONTACT_EMAIL;

/** A message to that e-mail, its subject already written. */
export const mailTo = (subject = 'Quero saber mais sobre a SIPAT Online') => `mailto:${contactEmail}?subject=${encodeURIComponent(subject)}`;
