import type { ShortenUrlRequest, ShortenUrlResponse, UrlListResponse } from '../types/api';

const API_BASE = import.meta.env.VITE_API_BASE_URL ?? '';

async function handleResponse<T>(res: Response): Promise<T> {
  if (!res.ok) {
    let message = `Request failed (${res.status})`;
    try {
      const body: unknown = await res.json();
      if (body && typeof body === 'object') {
        const problem = body as { errors?: unknown; detail?: unknown };
        const errors = problem.errors;
        const messages = errors && typeof errors === 'object' && !Array.isArray(errors)
          ? Object.values(errors).flatMap((value: unknown) =>
              Array.isArray(value) ? value.filter((item): item is string => typeof item === 'string' && item.trim().length > 0) : [])
          : [];
        if (messages.length > 0) message = messages.join(' ');
        else if (typeof problem.detail === 'string' && problem.detail.trim()) message = problem.detail;
      }
    } catch {
      // ignore parse errors
    }
    throw new Error(message);
  }
  // 204 No Content has no body
  if (res.status === 204) return undefined as T;
  return res.json() as Promise<T>;
}

export const api = {
  async shorten(request: ShortenUrlRequest): Promise<ShortenUrlResponse> {
    const r = await fetch(`${API_BASE}/shorten`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(request),
    });
    return await handleResponse<ShortenUrlResponse>(r);
  },

  async listAll(page?: number, pageSize?: number): Promise<UrlListResponse> {
    const params = new URLSearchParams();

    if (page !== undefined) {
      params.append('page', page.toString());
    }

    if (pageSize !== undefined) {
      params.append('pageSize', pageSize.toString());
    }

    const query = params.toString();
    const url = query ? `${API_BASE}/urls?${query}` : `${API_BASE}/urls`;
    const response = await fetch(url);

    return await handleResponse<UrlListResponse>(response);
  },

  async delete(alias: string): Promise<void> {
    const r = await fetch(`${API_BASE}/${encodeURIComponent(alias)}`, {
      method: 'DELETE',
    });
    return await handleResponse<void>(r);
  },
};
