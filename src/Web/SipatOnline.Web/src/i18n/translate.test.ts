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

  it('finds a text with a name in it, and translates the name when it knows it', () => {
    expect(translate('Capa de Trabalho em altura')).toBe('Portada de Trabalho em altura');
    expect(translate('Abrir Meus treinamentos')).toBe('Abrir Mis capacitaciones');
    expect(translate('Em uso (3 treinamentos)')).toBe('En uso (3 capacitaciones)');
    expect(translate('Gostei dos treinamentos')).toBe('Gostei dos treinamentos');
    // a second sentence the screen adds, with its space
    expect(translate('Remover Altura? Ele está em uso.')).toBe('¿Eliminar Altura? Está en uso.');
  });
});
