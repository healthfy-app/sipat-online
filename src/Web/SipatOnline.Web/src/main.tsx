import React from 'react';
import ReactDOM from 'react-dom/client';
// before everything else, so that every sheet keeps the place it always had
import './learningStyles';
import App from './App';
import './fonts.css';
import './styles.css';
import './Motion.css';
import './LoginPage.css';
import './AdminDesign.css';
import './ui/tailwind.css';
import './Shell.css';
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
    <App />
  </React.StrictMode>,
);
