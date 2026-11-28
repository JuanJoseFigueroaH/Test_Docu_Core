import { NotificationService } from './notification.service';
import { describe, it, expect, beforeEach, vi } from 'vitest';

describe('NotificationService', () => {
  let service: NotificationService;

  beforeEach(() => {
    service = new NotificationService();
  });

  it('should add a success notification', () => {
    service.success('Done!', 0);
    expect(service.notifications().length).toBe(1);
    expect(service.notifications()[0].type).toBe('success');
    expect(service.notifications()[0].message).toBe('Done!');
  });

  it('should add an error notification', () => {
    service.error('Failed', 0);
    expect(service.notifications()[0].type).toBe('error');
  });

  it('should dismiss a notification by id', () => {
    service.info('Test', 0);
    const id = service.notifications()[0].id;
    service.dismiss(id);
    expect(service.notifications().length).toBe(0);
  });

  it('should auto-dismiss after duration', async () => {
    vi.useFakeTimers();
    service.success('Auto', 100);
    expect(service.notifications().length).toBe(1);
    vi.advanceTimersByTime(150);
    expect(service.notifications().length).toBe(0);
    vi.useRealTimers();
  });

  it('should handle multiple notifications', () => {
    service.success('One', 0);
    service.error('Two', 0);
    service.warning('Three', 0);
    expect(service.notifications().length).toBe(3);
  });
});
