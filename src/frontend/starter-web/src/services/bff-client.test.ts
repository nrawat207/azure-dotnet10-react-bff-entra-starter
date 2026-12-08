import { afterEach, describe, expect, it, vi } from 'vitest';
import { getCurrentUser, logout } from './bff-client';

describe('BFF client', () => {
  afterEach(() => {
    vi.unstubAllGlobals();
  });

  it('treats an unauthenticated session as signed out', async () => {
    const fetchMock = vi.fn().mockResolvedValue({ status: 401, ok: false } as Response);
    vi.stubGlobal('fetch', fetchMock);

    await expect(getCurrentUser()).resolves.toBeNull();
    expect(fetchMock).toHaveBeenCalledWith('/bff/user', { credentials: 'same-origin' });
  });

  it('sends the antiforgery request token when logging out', async () => {
    const fetchMock = vi.fn()
      .mockResolvedValueOnce({ ok: true, json: async () => ({ requestToken: 'csrf-token' }) } as Response)
      .mockResolvedValueOnce({ ok: false } as Response);
    vi.stubGlobal('fetch', fetchMock);

    await expect(logout()).rejects.toThrow('Sign out failed.');

    expect(fetchMock).toHaveBeenNthCalledWith(1, '/bff/antiforgery', { credentials: 'same-origin' });
    expect(fetchMock).toHaveBeenNthCalledWith(2, '/bff/logout', {
      method: 'POST',
      credentials: 'same-origin',
      headers: { 'X-CSRF-TOKEN': 'csrf-token' }
    });
  });
});
