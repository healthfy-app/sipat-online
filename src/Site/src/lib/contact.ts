/** The sales conversation of SIPAT Online on WhatsApp, the same number the platform's upgrade buttons use. */
export const whatsapp = (text = 'Oi, quero saber mais sobre a SIPAT Online.') =>
  `https://api.whatsapp.com/send?phone=5521993222401&text=${encodeURIComponent(text)}`;
