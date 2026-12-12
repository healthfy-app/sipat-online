/** The sales conversation of SIPAT Online on WhatsApp (VITE_WHATSAPP in .env), the same number the platform's upgrade buttons use. */
export const whatsapp = (text = 'Oi, quero saber mais sobre a SIPAT Online.') =>
  `${import.meta.env.VITE_WHATSAPP}&text=${encodeURIComponent(text)}`;

/** A phone number as people write it, "(11) 93226-4036", from its digits, with or without the country's 55 in front. */
const written = (number: string) => {
  const digits = number.replace(/\D/g, '');
  const local = digits.length > 11 && digits.startsWith('55') ? digits.slice(2) : digits;
  return local.length === 10 || local.length === 11 ? `(${local.slice(0, 2)}) ${local.slice(2, -4)}-${local.slice(-4)}` : local;
};

/** The WhatsApp number as people write it: read from the address, so it has one place, the .env. */
export const whatsappNumber = written(new URL(import.meta.env.VITE_WHATSAPP).searchParams.get('phone') ?? '');

/** The phone someone answers (VITE_PHONE in .env): the link that calls it, and the number as people write it. */
export const phone = `tel:${import.meta.env.VITE_PHONE}`;
export const phoneNumber = written(import.meta.env.VITE_PHONE);

/** When someone answers the phone and the WhatsApp, as the old site says. */
export const serviceHours = 'Atendimento de segunda a sexta, das 8h às 20h, e aos sábados, das 8h às 13h.';

/** The e-mail of SIPAT Online (VITE_CONTACT_EMAIL in .env). */
export const contactEmail = import.meta.env.VITE_CONTACT_EMAIL;

/** A message to that e-mail, its subject already written. */
export const mailTo = (subject = 'Quero saber mais sobre a SIPAT Online') => `mailto:${contactEmail}?subject=${encodeURIComponent(subject)}`;
