import { RelativeTimePipe } from './relative-time.pipe';
import { describe, it, expect } from 'vitest';

describe('RelativeTimePipe', () => {
  const pipe = new RelativeTimePipe();

  it('should return empty string for null', () => {
    expect(pipe.transform(null)).toBe('');
  });

  it('should return empty string for undefined', () => {
    expect(pipe.transform(undefined)).toBe('');
  });

  it('should return "just now" for recent dates', () => {
    const now = new Date().toISOString();
    expect(pipe.transform(now)).toBe('just now');
  });

  it('should return minutes ago', () => {
    const fiveMinAgo = new Date(Date.now() - 5 * 60000).toISOString();
    expect(pipe.transform(fiveMinAgo)).toBe('5m ago');
  });

  it('should return hours ago', () => {
    const twoHrsAgo = new Date(Date.now() - 2 * 3600000).toISOString();
    expect(pipe.transform(twoHrsAgo)).toBe('2h ago');
  });

  it('should return days ago', () => {
    const threeDaysAgo = new Date(Date.now() - 3 * 86400000).toISOString();
    expect(pipe.transform(threeDaysAgo)).toBe('3d ago');
  });
});
