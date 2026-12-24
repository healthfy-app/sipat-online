import { describe, expect, it } from 'vitest';
import { colorContrast } from '@/branding';
import { cardColors } from './badge/cardColors';
import { dragged, firstFraming, framed, keepInside, MAX_ZOOM } from './badge/framing';
import { isLongEnough, isTheLogin } from './ownPassword';
import { posterPage } from './desk/poster';
import { pastedRecords, readRoster } from './roster/rosterText';
import { cleanKey, drawReceipt, keyInAddress, shownKey, signupAddress, writtenKey } from './signupKey';

describe('the key of a link', () => {
  it.each([['7k2m9-qxd4t-rb8wh', '7K2M9QXD4TRB8WH'], [' 7K2M9 QXD4T RB8WH ', '7K2M9QXD4TRB8WH'], ['OIL00-11111-22222', '011001111122222'], ['7K2M9–QXD4T—RB8WH', '7K2M9QXD4TRB8WH']])(
    'reads %s as the server does', (typed, key) => expect(cleanKey(typed)).toBe(key));

  it('comes after the "#", which no server ever receives, and only when it is whole', () => {
    expect(signupAddress('https://acme.sipatonline.com', '7k2m9qxd4trb8wh')).toBe('https://acme.sipatonline.com/cadastro#7K2M9-QXD4T-RB8WH');
    expect(keyInAddress('#7K2M9-QXD4T-RB8WH')).toBe('7K2M9QXD4TRB8WH');
    expect(keyInAddress('#7K2M9%2DQXD4T%2DRB8WH')).toBe('7K2M9QXD4TRB8WH');
    expect(keyInAddress('#7K2M9')).toBeNull();
    expect(keyInAddress('#Seguranca-2026')).toBe('SEGURANCA2026');
    expect(signupAddress('https://acme.sipatonline.com', 'SEGURANCA-2026')).toBe('https://acme.sipatonline.com/cadastro#SEGURANCA-2026');
    expect(writtenKey(' segurança  2026')).toBe('SEGURANCA-2026');
    expect(keyInAddress('#%E0%A4%A')).toBeNull();
    expect(keyInAddress('')).toBeNull();
    expect(shownKey('7K2M9QXD4TRB8WH')).toBe('7K2M9-QXD4T-RB8WH');
  });

  it('draws a receipt the server takes, and never the same', () => {
    const drawn = new Set(Array.from({ length: 50 }, drawReceipt));
    expect(drawn.size).toBe(50);
    for (const receipt of drawn) expect(receipt).toMatch(/^[\w-]{43}$/);
  });
});

// the same samples as SignupRulesTests, on the server: the two must agree, or a password passes here and is refused there
describe('the password a person chooses', () => {
  it.each(['123456', '111111', 'senha123', 'maria123', 'galo7verde', 'pão de queijo'])(
    'is %s if they want it', password => expect([isLongEnough(password), isTheLogin(password, '884123')]).toEqual([true, false]));
  it.each([['884123', '884123'], [' 884123 ', '884123'], ['MARIA.SOUZA', 'maria.souza']])('is not the login (%s)', (password, login) => expect(isTheLogin(password, login)).toBe(true));
  it('has the length of any password of the platform', () => expect([isLongEnough('ab1c2'), isLongEnough('')]).toEqual([false, false]));
});

describe('the framing of the picture', () => {
  const pictures = [{ width: 1200, height: 1600 }, { width: 1600, height: 900 }, { width: 64, height: 64 }];
  it.each(pictures)('never shows an empty corner of $width x $height, however it is dragged or brought closer', picture => {
    let framing = firstFraming(picture);
    for (let index = 0; index < 200; index++) {
      framing = index % 3 === 0 ? keepInside(picture, { ...framing, zoom: framing.zoom * (index % 2 === 0 ? 1.7 : 0.4) })
        : dragged(picture, framing, Math.sin(index) * 900, Math.cos(index * 1.3) * 900, 240);
      const { left, top, side } = framed(picture, framing);
      expect(Math.min(left, top)).toBeGreaterThanOrEqual(-1e-6);
      expect(left + side).toBeLessThanOrEqual(picture.width + 1e-6);
      expect(top + side).toBeLessThanOrEqual(picture.height + 1e-6);
      expect(framing.zoom).toBeGreaterThanOrEqual(1);
      expect(framing.zoom).toBeLessThanOrEqual(MAX_ZOOM);
    }
  });
});

describe('the company\'s colours on the cards', () => {
  it.each(['#0067C0', '#8B1E3F', '#FFD400', '#FFFFFF', '#000000', '#7FE0A6', '#FF6600', '#C0C0C0', '#1F2937'])('of %s are read over and under text', chosen => {
    const { solid, light, deep, soft, ink } = cardColors(chosen);
    expect(colorContrast(solid, '#ffffff')).toBeGreaterThanOrEqual(4.5);
    expect(colorContrast(deep, '#ffffff')).toBeGreaterThanOrEqual(4.5);
    expect(colorContrast(ink, soft)).toBeGreaterThanOrEqual(4.5);
    expect(colorContrast(solid, soft)).toBeGreaterThanOrEqual(3);
    expect(colorContrast(light, '#ffffff')).toBeGreaterThanOrEqual(3);
  });
  it('are SIPAT\'s own green for a company that never chose one, or has something that is not a colour', () => {
    for (const chosen of ['#1F2937', null, undefined, '', 'red', 'url(x)']) expect(cardColors(chosen).solid).toBe('#14694b');
  });
});

describe('the HR list', () => {
  it('goes by the header, whatever the order of the columns', () => {
    const read = readRoster(pastedRecords('Setor\tNome completo\tMatrícula\tUnidade\nProdução\tMaria Souza\t00123\tMatriz\n\t\t\t\nLimpeza\tJoão Lima\t124\tMatriz\n'));
    expect(read.error).toBeUndefined();
    expect(read.rows).toEqual([
      { row: 2, name: 'Maria Souza', registration: '00123', unit: 'Matriz', sector: 'Produção' },
      { row: 4, name: 'João Lima', registration: '124', unit: 'Matriz', sector: 'Limpeza' },
    ]);
  });
  it('without a header, takes the column of numbers as the registration and the first of the others as the name', () => {
    expect(readRoster(pastedRecords('Maria Souza;123\r\nJoão Lima;124')).rows).toEqual([{ row: 1, name: 'Maria Souza', registration: '123' }, { row: 2, name: 'João Lima', registration: '124' }]);
    expect(readRoster(pastedRecords('"123","Maria Souza"')).rows).toEqual([{ row: 1, name: 'Maria Souza', registration: '123' }]);
  });
  it('says what is missing', () => {
    expect(readRoster(pastedRecords('  \n ')).error).toMatch(/Nada para ler/);
    expect(readRoster(pastedRecords('Maria Souza\nJoão Lima')).error).toMatch(/duas colunas/);
    expect(readRoster(pastedRecords('Matrícula\tNome')).error).toMatch(/só tem o cabeçalho/);
  });
});

describe('the poster', () => {
  const poster = (company: string) => posterPage({ company, color: '#8B1E3F', logo: 'https://acme.sipatonline.com/logo?a=1&b="2"', name: 'Turno <1>', address: 'https://acme.sipatonline.com/cadastro#7K2M9-QXD4T-RB8WH', shownAddress: 'acme.sipatonline.com/cadastro', shownKey: '7K2M9-QXD4T-RB8WH', picture: false });
  it('has the code, where to go and the key to type', () => {
    const page = new DOMParser().parseFromString(poster('Acme'), 'text/html');
    expect(page.querySelector('.code svg path')).not.toBeNull();
    expect(page.querySelector('.typed')?.textContent).toContain('acme.sipatonline.com/cadastro');
    expect(page.querySelector('.key')?.textContent).toBe('7K2M9-QXD4T-RB8WH');
    expect(page.body.textContent).not.toContain('foto');
  });
  it('writes what the company typed as text, never as page', () => {
    const page = new DOMParser().parseFromString(poster('</style><script>alert(1)</script><img src=x onerror=alert(1)>'), 'text/html');
    expect(page.querySelectorAll('script')).toHaveLength(0);
    expect(page.querySelectorAll('img')).toHaveLength(1);
    expect(page.querySelector('.company')?.textContent).toContain('<script>');
    expect(page.querySelector('.name')?.textContent).toBe('Turno <1>');
    expect(page.querySelector('img')?.getAttribute('src')).toBe('https://acme.sipatonline.com/logo?a=1&b="2"');
  });
});
