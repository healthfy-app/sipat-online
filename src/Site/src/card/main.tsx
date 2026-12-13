import '@fontsource/plus-jakarta-sans/latin-400.css';
import '@fontsource/plus-jakarta-sans/latin-500.css';
import '@fontsource/plus-jakarta-sans/latin-600.css';
import '@fontsource/plus-jakarta-sans/latin-700.css';
import '@fontsource/plus-jakarta-sans/latin-800.css';
import '@fontsource/schibsted-grotesk/latin-800.css';
import { StrictMode } from 'react';
import { createRoot } from 'react-dom/client';
import { takeTicketFromAddress } from '../checkout/ticket';
import '../site.css';
import { CardPage } from './CardPage';

// The page where a card is typed (cartao/index.html). The fonts above are the site's two, as files of its own: this
// page asks nothing of Google, nor of anybody but the site and PicPay.

takeTicketFromAddress();

// A page the browser kept whole in memory and brings back (back and forward) starts again, with no card in it.
window.addEventListener('pageshow', event => { if (event.persisted) window.location.reload(); });

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <CardPage />
  </StrictMode>,
);
