import { Link } from 'react-router-dom';
import { cn } from '../lib/cn';
import { privacyAddress } from '../lib/address';
import { company, companyPage } from '../lib/company';
import { contactEmail, mailTo, phone, phoneNumber, serviceHours, whatsapp, whatsappNumber } from '../lib/contact';
import { Logo } from './Logo';
import { PartLink } from './PartLink';
import { guideAddress } from './SiteHeader';
import { container } from './ui';

const link = 'text-[#d6e6de] underline-offset-4 transition-colors duration-150 hover:text-white hover:underline focus-visible:rounded focus-visible:outline-2 focus-visible:outline-offset-4 focus-visible:outline-signal';

export function SiteFooter() {
  return (
    <footer className="bg-forest-950 py-12 text-[#b9cfc4]">
      <div className={cn(container, 'flex flex-col gap-8 md:flex-row md:items-start md:justify-between')}>
        <div className="flex flex-col gap-3">
          <Logo light />
          <p className="max-w-xs text-sm leading-relaxed">SIPAT e treinamentos em vídeo para empresas, no celular de cada pessoa.</p>
        </div>
        <nav aria-label="Rodapé" className="flex flex-wrap gap-x-7 gap-y-3 text-sm font-semibold md:max-w-[360px]">
          <PartLink part="planos" className={link}>Planos</PartLink>
          <PartLink part="duvidas" className={link}>Dúvidas</PartLink>
          <PartLink part="sobre" className={link}>Sobre nós</PartLink>
          <Link to={guideAddress} className={link}>O que é SIPAT</Link>
          <Link to={companyPage} className={link}>Dados cadastrais</Link>
          <a href={privacyAddress()} className={link}>Privacidade</a>
        </nav>
        <div className="flex flex-col gap-2 text-sm">
          <a href={whatsapp()} target="_blank" rel="noopener noreferrer" className={cn(link, 'font-semibold')}>WhatsApp {whatsappNumber}</a>
          <a href={phone} className={cn(link, 'font-semibold')}>Ligação {phoneNumber}</a>
          <a href={mailTo()} className={cn(link, 'font-semibold')}>{contactEmail}</a>
          <p className="max-w-[270px] leading-relaxed">{serviceHours}</p>
          <p className="mt-2">© {new Date().getFullYear()} SIPAT Online</p>
        </div>
      </div>
      <div className={cn(container, 'mt-10')}>
        <p className="border-t border-white/10 pt-6 text-[13px] leading-relaxed">
          {company.legalName}<br />CNPJ {company.cnpj}<br />{company.address}
        </p>
      </div>
    </footer>
  );
}
