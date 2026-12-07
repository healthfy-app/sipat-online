import { cn } from '../lib/cn';
import { privacyAddress } from '../lib/address';
import { whatsapp } from '../lib/contact';
import { Logo } from './Logo';
import { container } from './ui';

const link = 'text-[#d6e6de] underline-offset-4 transition-colors duration-150 hover:text-white hover:underline focus-visible:rounded focus-visible:outline-2 focus-visible:outline-offset-4 focus-visible:outline-signal';

export function SiteFooter() {
  return (
    <footer className="bg-forest-950 py-12 text-[#b9cfc4]">
      <div className={cn(container, 'flex flex-col gap-8 md:flex-row md:items-center md:justify-between')}>
        <div className="flex flex-col gap-3">
          <Logo light />
          <p className="max-w-xs text-sm leading-relaxed">SIPAT e treinamentos em vídeo para empresas, no celular de cada pessoa.</p>
        </div>
        <nav aria-label="Rodapé" className="flex flex-wrap gap-x-7 gap-y-3 text-sm font-semibold">
          <a href="#planos" className={link}>Planos</a>
          <a href="#duvidas" className={link}>Dúvidas</a>
          <a href={privacyAddress()} className={link}>Privacidade</a>
          <a href={whatsapp()} target="_blank" rel="noopener noreferrer" className={link}>WhatsApp</a>
        </nav>
        <p className="text-sm">© {new Date().getFullYear()} SIPAT Online</p>
      </div>
    </footer>
  );
}
