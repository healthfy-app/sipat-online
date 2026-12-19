import { useLocation } from 'react-router-dom';
import { ForgotPasswordForm } from './ForgotPasswordForm';
import { NewPasswordForm } from './NewPasswordForm';

/** The two pages of a forgotten password, for who is not signed in: asking for the way back, and the link of the e-mail. */
export default function PasswordRecoveryPage({ company }: { company: string }) {
  return useLocation().pathname === '/nova-senha' ? <NewPasswordForm company={company} /> : <ForgotPasswordForm company={company} />;
}
