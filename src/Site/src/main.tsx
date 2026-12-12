import { StrictMode } from 'react';
import { createRoot } from 'react-dom/client';
import { BrowserRouter } from 'react-router-dom';
import App from './App';
import { takeTicketFromAddress } from './checkout/ticket';
import { startFunnel } from './lib/funnel';
import './site.css';

takeTicketFromAddress();

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <BrowserRouter>
      <App />
    </BrowserRouter>
  </StrictMode>,
);

startFunnel();
