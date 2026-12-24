import { lazy, Suspense, useEffect, useRef } from 'react';
import { Navigate, Route, Routes, useLocation } from 'react-router-dom';
import { orderPage } from './checkout/ticket';
import { ErrorBoundary } from './components/ErrorBoundary';
import { guideAddress } from './components/SiteHeader';
import HomePage from './landing/HomePage';
import { companyPage, privacyPage } from './lib/company';
import { reloadIfMissing } from './lib/reload';

/** The checkout is its own piece of the bundle: who only reads the home page does not download it. */
const CheckoutPage = lazy(reloadIfMissing(() => import('./checkout/CheckoutPage')));
/** An order placed, from the payment to the portal: the checkout leads to it, and the e-mail of a paid order. */
const OrderPage = lazy(reloadIfMissing(() => import('./checkout/order/OrderPage')));
/** The guide to the SIPAT, too: it is read by whoever searches for the law, not by whoever comes to buy. */
const SipatPage = lazy(reloadIfMissing(() => import('./sipat/SipatPage')));
/** The company's registration, for the purchasing department that registers a supplier. */
const CompanyPage = lazy(reloadIfMissing(() => import('./company/CompanyPage')));
const PrivacyPage = lazy(reloadIfMissing(() => import('./privacy/PrivacyPage')));

/**
 * A new page starts at its top, or at the part its address names (/#planos). Moving between parts of the same page is
 * the browser's own anchor scroll, so only a change of page comes here.
 */
function ScrollOnPageChange() {
  const { pathname, hash } = useLocation();
  const arrivedAt = useRef(hash);
  arrivedAt.current = hash;
  useEffect(() => {
    const hash = arrivedAt.current;
    const part = hash ? document.getElementById(decodeURIComponent(hash.slice(1))) : null;
    if (part) part.scrollIntoView();
    else window.scrollTo(0, 0);
    // the hash is read once, when the page arrives: a later hash is a move inside the page
  }, [pathname]);
  return null;
}

export default function App() {
  const { key: address } = useLocation();
  return (
    <>
      <ScrollOnPageChange />
      <ErrorBoundary address={address}>
        <Suspense fallback={<div className="min-h-dvh bg-canvas" />}>
          <Routes>
            <Route path="/" element={<HomePage />} />
            <Route path="/contratar" element={<CheckoutPage />} />
            <Route path={orderPage} element={<OrderPage />} />
            <Route path={guideAddress} element={<SipatPage />} />
            <Route path={companyPage} element={<CompanyPage />} />
            <Route path={privacyPage} element={<PrivacyPage />} />
            <Route path="*" element={<Navigate replace to="/" />} />
          </Routes>
        </Suspense>
      </ErrorBoundary>
    </>
  );
}
