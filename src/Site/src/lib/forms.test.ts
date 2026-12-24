import { describe, expect, it } from 'vitest';
import { cnpjKey, digitsOf, displayName, isCnpj, isEmail, isPhone, maskCnpj, maskPhone } from './forms';

describe('the fields of the forms', () => {
  it('masks and checks a CNPJ, with letters too', () => {
    expect(maskCnpj('11222333000181')).toBe('11.222.333/0001-81');
    expect(cnpjKey('11.222.333/0001-81')).toBe('11222333000181');
    expect(isCnpj('11.222.333/0001-81')).toBe(true);
    expect(isCnpj('11.222.333/0001-82')).toBe(false);
    expect(isCnpj('00.000.000/0000-00')).toBe(false);
    expect(isCnpj('12.ABC.345/01DE-35')).toBe(true);
  });

  it('masks and checks a phone', () => {
    expect(maskPhone('31999990000')).toBe('(31) 99999-0000');
    expect(maskPhone('3133330000')).toBe('(31) 3333-0000');
    expect(isPhone('(31) 99999-0000')).toBe(true);
    expect(isPhone('99999-0000')).toBe(false);
  });

  it('takes the country out of a phone pasted with it, and leaves the area code 55 alone', () => {
    expect(maskPhone('+55 11 99999-0000')).toBe('(11) 99999-0000');
    expect(maskPhone('551133330000')).toBe('(11) 3333-0000');
    expect(maskPhone('+55 (55) 99999-0000')).toBe('(55) 99999-0000');
    expect(maskPhone('55999990000')).toBe('(55) 99999-0000');
    // a digit too many
    expect(maskPhone('(55) 99999-00001')).toBe('(55) 99999-0000');
  });

  it('keeps the digits and checks an e-mail', () => {
    expect(digitsOf('1.500 pessoas')).toBe('1500');
    expect(isEmail(' ana@empresa.test ')).toBe(true);
    expect(isEmail('ana@empresa')).toBe(false);
  });

  it('names a company from the records of the Receita', () => {
    expect(displayName('BOA SAFRA ALIMENTOS LTDA', null)).toBe('Boa Safra Alimentos');
    expect(displayName('BOA SAFRA ALIMENTOS LTDA', 'MATRIZ')).toBe('Boa Safra Alimentos');
    expect(displayName('COMERCIO DE FRUTAS SA', 'CASA DA FRUTA')).toBe('Casa da Fruta');
  });
});
