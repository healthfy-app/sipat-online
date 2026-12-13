import { Link } from 'react-router-dom';
import { Logo } from '../components/Logo';
import { homeLink, PurchaseBar } from './PurchaseBar';

/** The top of the purchase and of the order, inside the app: the way home is a link of the app's own. */
export function CheckoutHeader({ test }: { test: boolean }) {
  return <PurchaseBar test={test} home={<Link to="/" aria-label="SIPAT Online, voltar para o início" className={homeLink}><Logo /></Link>} />;
}
