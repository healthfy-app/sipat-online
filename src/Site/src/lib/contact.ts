/** The sales conversation of SIPAT Online on WhatsApp (VITE_WHATSAPP in .env), the same number the platform's upgrade buttons use. */
export const whatsapp = (text = 'Oi, quero saber mais sobre a SIPAT Online.') =>
  `${import.meta.env.VITE_WHATSAPP}&text=${encodeURIComponent(text)}`;
