import { describe, expect, it } from 'vitest';
import { videoVersions } from './videoVersions';

describe('videoVersions', () => {
  it('lists the versions made, best first, each with its way through our server', () => {
    expect(videoVersions('/api/platform/catalog/videos/1/file', { hasFhd1080: true, hasSd480: true })).toEqual([
      { src: '/api/platform/catalog/videos/1/file?quality=1080p', quality: '1080p', fallback: '/api/platform/catalog/videos/1/file?quality=1080p&via=server' },
      { src: '/api/platform/catalog/videos/1/file', quality: '720p', fallback: '/api/platform/catalog/videos/1/file?via=server' },
      { src: '/api/platform/catalog/videos/1/file?quality=480p', quality: '480p', fallback: '/api/platform/catalog/videos/1/file?quality=480p&via=server' },
    ]);
  });

  it('a video with one version has one source, with no quality to name', () => {
    expect(videoVersions('/api/admin/training-editor/videos/1/file')).toEqual([
      { src: '/api/admin/training-editor/videos/1/file', quality: undefined, fallback: '/api/admin/training-editor/videos/1/file?via=server' },
    ]);
  });

  it('an address that is not ours has no other way', () => {
    expect(videoVersions('blob:http://localhost/123')).toEqual([{ src: 'blob:http://localhost/123', quality: undefined }]);
    expect(videoVersions('https://example.test/a.mp4', { hasSd480: true })).toEqual([
      { src: 'https://example.test/a.mp4', quality: '720p' },
      { src: 'https://example.test/a.mp4?quality=480p', quality: '480p' },
    ]);
  });
});
