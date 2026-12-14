import { StrictMode } from 'react';
import { createRoot } from 'react-dom/client';
import { BrowserRouter } from 'react-router-dom';
import App from './App';
import { takeTicketFromAddress } from './checkout/ticket';
import { startAds } from './lib/ads';
import './site.css';

takeTicketFromAddress();
// after the ticket left the address: the tag reads the page's address
startAds();

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <BrowserRouter>
      <App />
    </BrowserRouter>
  </StrictMode>,
);
