import React from 'react';
import ReactDOM from 'react-dom/client';
import App from './App';
import { ErrorBoundary } from './components/ErrorBoundary';
import './fonts.css';
import './styles.css';
import './Motion.css';
import './AdminDesign.css';
import './ui/tailwind.css';
import { installErrorReporting } from './telemetry';
import { rememberLinkedTraining } from './trainings/trainingLink';
import { startSiteLanguage } from './i18n/start';
import { installVitalsReporting } from './vitals';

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
