import { describe, expect, it } from 'vitest';
import { ApiError } from '@/api';
import { getLearningErrorMessage } from './learningHelpers';

describe('getLearningErrorMessage', () => {
  it('blames the environment only for videos that are not set up', () => {
    expect(getLearningErrorMessage(new ApiError('x', 503, 'learning.platform_course.storage_unconfigured'))).toContain('não está configurada');
    expect(getLearningErrorMessage(new ApiError('x', 503))).toBe('Não conseguimos falar com o servidor agora. Tente de novo em instantes.');
  });
});
