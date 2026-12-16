import { describe, it, expect, vi, beforeEach } from 'vitest';
import { api } from '../api';

describe('api service', () => {
  beforeEach(() => {
    vi.restoreAllMocks();
  });

  it('shorten sends POST to /shorten with correct body', async () => {
    const mockResponse = { alias: 'abc', fullUrl: 'https://ex.com', shortUrl: 'http://host/abc' };
    globalThis.fetch = vi.fn().mockResolvedValue({
      ok: true,
      status: 201,
      json: async () => mockResponse,
    } as Response);

    const result = await api.shorten({ fullUrl: 'https://ex.com', customAlias: 'abc' });

    expect(fetch).toHaveBeenCalledWith('/shorten', expect.objectContaining({
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ fullUrl: 'https://ex.com', customAlias: 'abc' }),
    }));
    expect(result).toEqual(mockResponse);
  });

  it('shorten throws with the problem detail from API on failure', async () => {
    globalThis.fetch = vi.fn().mockResolvedValue({
      ok: false,
      status: 409,
      json: async () => ({ status: 409, title: 'Conflict', detail: 'Alias already taken.' }),
    } as Response);

    await expect(api.shorten({ fullUrl: 'https://ex.com', customAlias: 'taken' }))
      .rejects.toThrow('Alias already taken.');
  });

  it('uses the detail message from a problem response', async () => {
    globalThis.fetch = vi.fn().mockResolvedValue({
      ok: false,
      status: 500,
      json: async () => ({ status: 500, detail: 'An unexpected error occurred. Please try again later.' }),
    } as Response);

    await expect(api.listAll())
      .rejects.toThrow('An unexpected error occurred. Please try again later.');
  });

  it('uses all field errors from a validation problem response', async () => {
    globalThis.fetch = vi.fn().mockResolvedValue({
      ok: false,
      status: 400,
      json: async () => ({
        title: 'One or more validation errors occurred.',
        status: 400,
        detail: 'Validation failed.',
        errors: { FullUrl: ['fullUrl is required.', 'fullUrl must be a valid URL.'], CustomAlias: ['Invalid alias.'] },
      }),
    } as Response);

    await expect(api.shorten({ fullUrl: '' })).rejects.toThrow(
      'fullUrl is required. fullUrl must be a valid URL. Invalid alias.',
    );
  });

  it('falls back to detail when validation errors contain no messages', async () => {
    globalThis.fetch = vi.fn().mockResolvedValue({
      ok: false,
      status: 400,
      json: async () => ({ errors: { FullUrl: [] }, detail: 'Invalid request.' }),
    } as Response);

    await expect(api.listAll()).rejects.toThrow('Invalid request.');
  });

  it('falls back to the status when a problem response has no detail', async () => {
    globalThis.fetch = vi.fn().mockResolvedValue({
      ok: false,
      status: 400,
      json: async () => ({ status: 400, title: 'Bad Request' }),
    } as Response);

    await expect(api.listAll()).rejects.toThrow('Request failed (400)');
  });

  it('listAll sends GET to /urls', async () => {
    globalThis.fetch = vi.fn().mockResolvedValue({
      ok: true,
      status: 200,
      json: async () => [],
    } as Response);

    await api.listAll();

    expect(fetch).toHaveBeenCalledWith('/urls');
  });

  it('listAll sends page query parameter when provided', async () => {
    const mockResponse = {
      totalCount: 25,
      page: 2,
      pageSize: 10,
      items: [{ alias: 'test', fullUrl: 'https://test.com', shortUrl: 'http://host/test' }],
    };
    globalThis.fetch = vi.fn().mockResolvedValue({
      ok: true,
      status: 200,
      json: async () => mockResponse,
    } as Response);

    await api.listAll(2);

    expect(fetch).toHaveBeenCalledWith('/urls?page=2');
  });

  it('listAll sends pageSize query parameter when provided', async () => {
    const mockResponse = {
      totalCount: 25,
      page: 1,
      pageSize: 20,
      items: [],
    };
    globalThis.fetch = vi.fn().mockResolvedValue({
      ok: true,
      status: 200,
      json: async () => mockResponse,
    } as Response);

    await api.listAll(undefined, 20);

    expect(fetch).toHaveBeenCalledWith('/urls?pageSize=20');
  });

  it('listAll sends both page and pageSize query parameters', async () => {
    const mockResponse = {
      totalCount: 25,
      page: 3,
      pageSize: 5,
      items: [],
    };
    globalThis.fetch = vi.fn().mockResolvedValue({
      ok: true,
      status: 200,
      json: async () => mockResponse,
    } as Response);

    await api.listAll(3, 5);

    expect(fetch).toHaveBeenCalledWith('/urls?page=3&pageSize=5');
  });

  it('listAll returns pagination metadata', async () => {
    const mockResponse = {
      totalCount: 100,
      page: 2,
      pageSize: 10,
      items: [
        { alias: 'item1', fullUrl: 'https://url1.com', shortUrl: 'http://host/item1' },
        { alias: 'item2', fullUrl: 'https://url2.com', shortUrl: 'http://host/item2' },
      ],
    };
    globalThis.fetch = vi.fn().mockResolvedValue({
      ok: true,
      status: 200,
      json: async () => mockResponse,
    } as Response);

    const result = await api.listAll(2, 10);

    expect(result.totalCount).toBe(100);
    expect(result.page).toBe(2);
    expect(result.pageSize).toBe(10);
    expect(result.items.length).toBe(2);
  });

  it('delete sends DELETE to /{alias}', async () => {
    globalThis.fetch = vi.fn().mockResolvedValue({
      ok: true,
      status: 204,
      json: async () => undefined,
    } as Response);

    await api.delete('my-alias');

    expect(fetch).toHaveBeenCalledWith('/my-alias', expect.objectContaining({ method: 'DELETE' }));
  });

  it('delete throws on 404', async () => {
    globalThis.fetch = vi.fn().mockResolvedValue({
      ok: false,
      status: 404,
      json: async () => ({ status: 404, title: 'Not Found', detail: "No URL found for alias 'ghost'." }),
    } as Response);

    await expect(api.delete('ghost'))
      .rejects.toThrow("No URL found for alias 'ghost'.");
  });
});
