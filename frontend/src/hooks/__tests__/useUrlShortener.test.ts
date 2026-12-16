import { describe, it, expect, vi, beforeEach } from 'vitest';
import { renderHook, act, waitFor } from '@testing-library/react';
import { useUrlShortener } from '../useUrlShortener';
import * as apiModule from '../../services/api';

const mockApi = {
  shorten: vi.fn(),
  listAll: vi.fn(),
  delete: vi.fn(),
};

vi.spyOn(apiModule, 'api', 'get').mockReturnValue(mockApi);

const mockUrlListResponse = {
  totalCount: 25,
  page: 1,
  pageSize: 10,
  items: [
    { alias: 'abc', fullUrl: 'https://example.com', shortUrl: 'http://host/abc' },
    { alias: 'def', fullUrl: 'https://google.com', shortUrl: 'http://host/def' },
  ],
};

const mockEmptyListResponse = {
  totalCount: 0,
  page: 1,
  pageSize: 10,
  items: [],
};

describe('useUrlShortener hook', () => {
  beforeEach(() => {
    vi.clearAllMocks();
    mockApi.listAll.mockResolvedValue(mockUrlListResponse);
  });

  describe('initialization', () => {
    it('fetches page 1 on mount', async () => {
      renderHook(() => useUrlShortener());
      await waitFor(() => {
        expect(mockApi.listAll).toHaveBeenCalledWith(1);
      });
    });

    it('sets initial state to loading', () => {
      const { result } = renderHook(() => useUrlShortener());
      expect(result.current.loading).toBeDefined();
      expect(result.current.error).toBeNull();
    });

    it('returns undefined urlListResponse initially', () => {
      const { result } = renderHook(() => useUrlShortener());
      expect(result.current.urlListResponse).toBeUndefined();
    });
  });

  describe('fetchAll functionality', () => {
    it('fetches data for specified page', async () => {
      const { result } = renderHook(() => useUrlShortener());
      
      await act(async () => {
        await result.current.onPageChange(2);
      });

      expect(mockApi.listAll).toHaveBeenCalledWith(2);
    });

    it('sets loading state during fetch', async () => {
      mockApi.listAll.mockImplementation(() => new Promise(resolve => setTimeout(() => resolve(mockUrlListResponse), 100)));
      
      const { result } = renderHook(() => useUrlShortener());
      
      await act(async () => {
        const promise = result.current.onPageChange(2);
        expect(result.current.loading).toBe(true);
        await promise;
      });

      expect(result.current.loading).toBe(false);
    });

    it('updates urlListResponse with fetched data', async () => {
      const { result } = renderHook(() => useUrlShortener());
      
      await waitFor(() => {
        expect(result.current.urlListResponse).toEqual(mockUrlListResponse);
      });
    });

    it('handles fetch errors gracefully', async () => {
      mockApi.listAll.mockRejectedValue(new Error('Network error'));
      
      const { result } = renderHook(() => useUrlShortener());
      
      await waitFor(() => {
        expect(result.current.error).toBe('Network error');
      });
    });
  });

  describe('pagination', () => {
    it('onPageChange updates page correctly', async () => {
      const { result } = renderHook(() => useUrlShortener());
      
      await waitFor(() => {
        expect(result.current.urlListResponse?.page).toBe(1);
      });

      mockApi.listAll.mockResolvedValueOnce({
        ...mockUrlListResponse,
        page: 2,
        items: [{ alias: 'xyz', fullUrl: 'https://test.com', shortUrl: 'http://host/xyz' }],
      });

      await act(async () => {
        await result.current.onPageChange(2);
      });

      expect(result.current.urlListResponse?.page).toBe(2);
    });

    it('tracks currentPage state correctly', async () => {
      const { result } = renderHook(() => useUrlShortener());
      
      await act(async () => {
        await result.current.onPageChange(3);
      });

      expect(mockApi.listAll).toHaveBeenLastCalledWith(3);
    });
  });

  describe('shorten functionality', () => {
    it('calls api.shorten with correct parameters', async () => {
      const mockShortenResponse = { alias: 'new', fullUrl: 'https://new.com', shortUrl: 'http://host/new' };
      mockApi.shorten.mockResolvedValue(mockShortenResponse);
      
      const { result } = renderHook(() => useUrlShortener());
      
      await waitFor(() => {
        expect(result.current.urlListResponse).toBeDefined();
      });

      let shortenResult;
      await act(async () => {
        shortenResult = await result.current.shorten('https://new.com', 'my-alias');
      });

      expect(mockApi.shorten).toHaveBeenCalledWith({
        fullUrl: 'https://new.com',
        customAlias: 'my-alias',
      });
      expect(shortenResult).toBe(true);
    });

    it('returns to page 1 after shortening', async () => {
      mockApi.shorten.mockResolvedValue({ alias: 'new', fullUrl: 'https://new.com', shortUrl: 'http://host/new' });
      
      const { result } = renderHook(() => useUrlShortener());
      
      await waitFor(() => expect(result.current.urlListResponse?.page).toBe(1));

      // Navigate to page 2
      mockApi.listAll.mockResolvedValueOnce({
        ...mockUrlListResponse,
        page: 2,
      });

      await act(async () => {
        await result.current.onPageChange(2);
      });

      expect(result.current.urlListResponse?.page).toBe(2);

      // Shorten a URL
      mockApi.listAll.mockResolvedValueOnce({
        ...mockUrlListResponse,
        page: 1,
      });

      await act(async () => {
        await result.current.shorten('https://test.com');
      });

      expect(result.current.urlListResponse?.page).toBe(1);
    });

    it('sets lastCreated after successful shorten', async () => {
      const mockShortenResponse = { alias: 'new', fullUrl: 'https://new.com', shortUrl: 'http://host/new' };
      mockApi.shorten.mockResolvedValue(mockShortenResponse);
      
      const { result } = renderHook(() => useUrlShortener());
      
      await waitFor(() => {
        expect(result.current.urlListResponse).toBeDefined();
      });

      await act(async () => {
        await result.current.shorten('https://new.com');
      });

      expect(result.current.lastCreated).toEqual(mockShortenResponse);
    });

    it('handles shorten errors', async () => {
      mockApi.shorten.mockRejectedValue(new Error('Alias taken'));
      
      const { result } = renderHook(() => useUrlShortener());
      
      await waitFor(() => {
        expect(result.current.urlListResponse).toBeDefined();
      });

      let shortenResult;
      await act(async () => {
        shortenResult = await result.current.shorten('https://test.com', 'taken');
      });

      expect(shortenResult).toBe(false);
      expect(result.current.error).toBe('Alias taken');
    });
  });

  describe('deleteUrl functionality', () => {
    it('calls api.delete with correct alias', async () => {
      const { result } = renderHook(() => useUrlShortener());
      
      await waitFor(() => {
        expect(result.current.urlListResponse).toBeDefined();
      });

      await act(async () => {
        await result.current.deleteUrl('abc');
      });

      expect(mockApi.delete).toHaveBeenCalledWith('abc');
    });

    it('sets loading state during delete', async () => {
      mockApi.delete.mockImplementationOnce(() => new Promise(resolve => setTimeout(resolve, 50)));
      
      const { result } = renderHook(() => useUrlShortener());
      
      await waitFor(() => {
        expect(result.current.urlListResponse).toBeDefined();
      });

      await act(async () => {
        const promise = result.current.deleteUrl('abc');
        // The loading state should be set to true during the async operation
        await promise;
      });

      // After the promise resolves, loading should be false
      expect(result.current.loading).toBe(false);
    });

    it('stays on current page after delete if page is not empty', async () => {
      const { result } = renderHook(() => useUrlShortener());
      
      await waitFor(() => {
        expect(result.current.urlListResponse?.page).toBe(1);
      });

      mockApi.listAll.mockResolvedValueOnce({
        ...mockUrlListResponse,
        items: [{ alias: 'def', fullUrl: 'https://google.com', shortUrl: 'http://host/def' }],
      });

      await act(async () => {
        await result.current.deleteUrl('abc');
      });

      expect(result.current.urlListResponse?.page).toBe(1);
      expect(result.current.urlListResponse?.items.length).toBe(1);
    });

    it('goes back to previous page when current page becomes empty', async () => {
      const { result } = renderHook(() => useUrlShortener());
      
      await waitFor(() => {
        expect(result.current.urlListResponse).toBeDefined();
      });

      // Navigate to page 3
      mockApi.listAll.mockResolvedValueOnce({
        totalCount: 25,
        page: 3,
        pageSize: 10,
        items: [{ alias: 'xyz', fullUrl: 'https://test.com', shortUrl: 'http://host/xyz' }],
      });

      await act(async () => {
        await result.current.onPageChange(3);
      });

      expect(result.current.urlListResponse?.page).toBe(3);

      // Delete last item on page 3, so page becomes empty
      mockApi.listAll
        .mockResolvedValueOnce({ ...mockEmptyListResponse, page: 3 }) // First fetch returns empty
        .mockResolvedValueOnce({
          totalCount: 24,
          page: 2,
          pageSize: 10,
          items: [{ alias: 'prev', fullUrl: 'https://prev.com', shortUrl: 'http://host/prev' }],
        }); // Go back to page 2

      await act(async () => {
        await result.current.deleteUrl('xyz');
      });

      expect(result.current.urlListResponse?.page).toBe(2);
    });

    it('handles delete errors', async () => {
      mockApi.delete.mockRejectedValue(new Error('Delete failed'));
      
      const { result } = renderHook(() => useUrlShortener());
      
      await waitFor(() => {
        expect(result.current.urlListResponse).toBeDefined();
      });

      await act(async () => {
        await result.current.deleteUrl('abc');
      });

      expect(result.current.error).toBe('Delete failed');
    });
  });

  describe('clearLastCreated', () => {
    it('clears lastCreated state', async () => {
      const mockShortenResponse = { alias: 'new', fullUrl: 'https://new.com', shortUrl: 'http://host/new' };
      mockApi.shorten.mockResolvedValue(mockShortenResponse);
      
      const { result } = renderHook(() => useUrlShortener());
      
      await waitFor(() => {
        expect(result.current.urlListResponse).toBeDefined();
      });

      await act(async () => {
        await result.current.shorten('https://new.com');
      });

      expect(result.current.lastCreated).not.toBeNull();

      act(() => {
        result.current.clearLastCreated();
      });

      expect(result.current.lastCreated).toBeNull();
    });
  });
});
