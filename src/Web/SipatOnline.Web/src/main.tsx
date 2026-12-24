import React from 'react';
import ReactDOM from 'react-dom/client';
import App from './App';
import { ErrorBoundary } from './components/ErrorBoundary';
// every sheet comes with the first page, the player's too, and in this order: one loaded later, with its page, would win
// over the ones before it and change the look
import '@sipat/video-player/style.css';
import './fonts.css';
import './ui/tailwind.css';
import { installErrorReporting } from './lib/telemetry';
import { rememberLinkedTraining } from './trainings/trainingLink';
import { startSiteLanguage } from './i18n/start';
import { installVitalsReporting } from './lib/vitals';

installErrorReporting();
// how fast the page is on this device, for the observability dashboard
installVitalsReporting();
// a session that starts on the link of a training remembers it through the login
rememberLinkedTraining();
// the language chosen on this device; Portuguese does nothing
void startSiteLanguage();

ReactDOM.createRoot(document.getElementById('root')!).render(
  <React.StrictMode>
    <ErrorBoundary full>
      <App />
    </ErrorBoundary>
  </React.StrictMode>,
);
