import { FileSizePipe } from './file-size.pipe';
import { describe, it, expect } from 'vitest';

describe('FileSizePipe', () => {
  const pipe = new FileSizePipe();

  it('should return "0 B" for 0', () => {
    expect(pipe.transform(0)).toBe('0 B');
  });

  it('should return "0 B" for null', () => {
    expect(pipe.transform(null)).toBe('0 B');
  });

  it('should format bytes', () => {
    expect(pipe.transform(500)).toBe('500 B');
  });

  it('should format kilobytes', () => {
    expect(pipe.transform(1024)).toBe('1.0 KB');
  });

  it('should format megabytes', () => {
    expect(pipe.transform(1048576)).toBe('1.0 MB');
  });

  it('should format with decimals', () => {
    expect(pipe.transform(1536)).toBe('1.5 KB');
  });
});
