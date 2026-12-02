import { describe, expect, it } from 'vitest';
import { ago, deviceOf, late, searchFaq } from './helpText';
import { allSubjects, companySubjects, personSubjects, subjectOf, supportSubject } from './subjects';

describe('what goes with a request for help', () => {
  it.each([
    ['Mozilla/5.0 (Linux; Android 14; SM-A546E) AppleWebKit/537.36 (KHTML, like Gecko) SamsungBrowser/27.0 Chrome/125.0.0.0 Mobile Safari/537.36', 'Samsung Internet 27, Android 14'],
    ['Mozilla/5.0 (Linux; Android 10; K) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/142.0.0.0 Mobile Safari/537.36', 'Chrome 142, Android 10'],
    ['Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/142.0.0.0 Safari/537.36 Edg/142.0.0.0', 'Edge 142, Windows'],
    ['Mozilla/5.0 (iPhone; CPU iPhone OS 18_1 like Mac OS X) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/18.1 Mobile/15E148 Safari/604.1', 'Safari 18, iOS 18'],
    ['Mozilla/5.0 (X11; Linux x86_64; rv:140.0) Gecko/20100101 Firefox/140.0', 'Firefox 140, Linux'],
  ])('names the browser and the system of %s', (agent, name) => {
    expect(deviceOf(agent, { width: 412.4, height: 915 }, '1.13.0')).toBe(`${name}, tela 412×915, versão 1.13.0`);
  });

  it('says only what it knows', () => {
    expect(deviceOf('curl/8', { width: 800, height: 600 }, '')).toBe('tela 800×600');
  });
});

describe('how long someone waits', () => {
  const now = new Date('2026-12-01T12:00:00Z');
  it.each([
    ['2026-12-01T11:59:40Z', 'agora'], ['2026-12-01T11:55:00Z', 'há 5 min'], ['2026-12-01T09:10:00Z', 'há 2 h'],
    ['2026-11-30T11:00:00Z', 'há 1 dia'], ['2026-11-28T11:00:00Z', 'há 3 dias'], ['2026-12-01T12:00:30Z', 'agora'],
  ])('%s is %s', (at, said) => { expect(ago(at, now)).toBe(said); });

  it('calls late what waits for more than a day', () => {
    expect(late('2026-11-30T11:00:00Z', now)).toBe(true);
    expect(late('2026-11-30T13:00:00Z', now)).toBe(false);
    expect(late(null, now)).toBe(false);
  });
});

describe('the frequent questions', () => {
  const faq = [{ question: 'O vídeo trava. E agora?', answer: 'Use o wi-fi.' }, { question: 'Onde está o meu certificado?', answer: 'Em Meus certificados.' }];
  it('are found by any of their words, with or without accents', () => {
    expect(searchFaq(faq, 'video WI-FI')).toEqual([faq[0]]);
    expect(searchFaq(faq, '  ')).toEqual(faq);
    expect(searchFaq(faq, 'senha')).toEqual([]);
  });
});

describe('the subjects', () => {
  it('are each one once, and another subject is always the last', () => {
    for (const list of [personSubjects, companySubjects, allSubjects]) {
      expect(new Set(list.map(subject => subject.id)).size).toBe(list.length);
      expect(list.at(-1)?.id).toBe('outro');
    }
  });

  it('of a person lead to one the operation knows', () => {
    for (const subject of personSubjects) expect(companySubjects.map(item => item.id)).toContain(supportSubject(subject.id));
    expect(subjectOf('nobody knows').id).toBe('outro');
  });
});
