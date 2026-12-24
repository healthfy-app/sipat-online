import { describe, expect, it } from 'vitest';
import { createTranslator } from './translate';

const translate = createTranslator({
  'Sair': 'Salir',
  'Meus treinamentos': 'Mis capacitaciones',
  '{} de {} vídeos': '{} de {} videos',
  'Capa de {}': 'Portada de {}',
  'Abrir {}': 'Abrir {}',
  'Em uso ({})': 'En uso ({})',
  '{} treinamentos': '{} capacitaciones',
  'Remover {}?{}': '¿Eliminar {}?{}',
  'Ele está em uso.': 'Está en uso.',
  '{} de {} pessoas': '{} de {} personas',
  'Ele está em {}.': 'Está en {}.',
  'Publicado em {}': 'Publicado en {}',
  '"{}" foi publicado.': '"{}" fue publicada.',
});

describe('the dictionary of the site', () => {
  it('translates a whole text and keeps the spaces around it', () => {
    expect(translate('Sair')).toBe('Salir');
    expect(translate('  Meus   treinamentos\n')).toBe('  Mis capacitaciones\n');
  });

  it('leaves alone what it does not know, numbers and names', () => {
    expect(translate('Rafael Palma')).toBe('Rafael Palma');
    expect(translate('42')).toBe('42');
    expect(translate('')).toBe('');
  });

  it('finds a text by its shape when it has numbers in it', () => {
    expect(translate('3 de 10 vídeos')).toBe('3 de 10 videos');
    expect(translate('1.250 de 3.000 vídeos')).toBe('1.250 de 3.000 videos');
  });

  it('reads piece by piece what a middle dot puts side by side', () => {
    expect(translate('Ana Souza · 3 de 10 vídeos · 2 treinamentos')).toBe('Ana Souza · 3 de 10 videos · 2 capacitaciones');
    expect(translate('Capa de Altura · Sair')).toBe('Portada de Altura · Salir');
    // the other side of the dot is another element of the page
    expect(translate(' · 2 treinamentos')).toBe(' · 2 capacitaciones');
    expect(translate('Sair · ')).toBe('Salir · ');
  });

  it('keeps a name with a dot in it whole, inside the sentence that says it', () => {
    expect(translate('Ele está em Produção · Turno A.')).toBe('Está en Produção · Turno A.');
    expect(translate('Publicado em Produção · Turno A')).toBe('Publicado en Produção · Turno A');
    // no part of the name is translated, not even one the dictionary knows
    expect(translate('"Meus treinamentos · Turno A" foi publicado.')).toBe('"Meus treinamentos · Turno A" fue publicada.');
    expect(translate('Ele está em Turno A · Meus treinamentos.')).toBe('Está en Turno A · Meus treinamentos.');
  });

  it('still reads piece by piece a line that ends like a sentence', () => {
    expect(translate('Produção · 3 de 10 pessoas')).toBe('Produção · 3 de 10 personas');
    expect(translate('Capa de Altura · Ele está em Matriz.')).toBe('Portada de Altura · Está en Matriz.');
  });

  it('finds a text with a name in it, and translates the name when it knows it', () => {
    expect(translate('Capa de Trabalho em altura')).toBe('Portada de Trabalho em altura');
    expect(translate('Abrir Meus treinamentos')).toBe('Abrir Mis capacitaciones');
    expect(translate('Em uso (3 treinamentos)')).toBe('En uso (3 capacitaciones)');
    expect(translate('Gostei dos treinamentos')).toBe('Gostei dos treinamentos');
    // a second sentence the screen adds, with its space
    expect(translate('Remover Altura? Ele está em uso.')).toBe('¿Eliminar Altura? Está en uso.');
  });
});
