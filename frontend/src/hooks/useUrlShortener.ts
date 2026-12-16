import { useState, useCallback, useEffect } from 'react';
import { api } from '../services/api';
import type { ShortenUrlResponse, UrlListResponse } from '../types/api';

interface UseUrlShortenerReturn {
  urlListResponse: UrlListResponse | undefined;
  loading: boolean;
  error: string | null;
  lastCreated: ShortenUrlResponse | null;
  shorten: (fullUrl: string, customAlias?: string) => Promise<boolean>;
  deleteUrl: (alias: string) => Promise<void>;
  clearLastCreated: () => void;
  onPageChange: (page: number) => Promise<void>;
}

export function useUrlShortener(): UseUrlShortenerReturn {
  const [urlListResponse, setUrls] = useState<UrlListResponse>();
  const [currentPage, setCurrentPage] = useState(1); 
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [lastCreated, setLastCreated] = useState<ShortenUrlResponse | null>(null);

  const fetchAll = useCallback(async (page: number) => {
    setLoading(true);
    setError(null);

    try {
      const data = await api.listAll(page);
      setUrls(data);
      setCurrentPage(page);
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Failed to load URLs.');
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    fetchAll(1);
  }, [fetchAll]);

  const shorten = useCallback(async (fullUrl: string, customAlias?: string) => {
    setError(null);
    setLastCreated(null);

    try {
      const result = await api.shorten({ fullUrl, customAlias: customAlias || undefined });
      setLastCreated(result);
      // Refresh the list
      await fetchAll(1);
      return true;
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Failed to shorten URL.');
      return false;
    }
  }, [fetchAll]);

  const deleteUrl = useCallback(async (alias: string) => {
    setError(null);
    setLoading(true); 

    try {
      await api.delete(alias);
      
      // Try fetching current page
      let pageToFetch = currentPage;
      let data = await api.listAll(pageToFetch);
      
      // If empty and not on page 1, go back one page
      if (data.items.length === 0 && pageToFetch > 1) {
        pageToFetch = currentPage - 1;
        data = await api.listAll(pageToFetch);
      }
      
      setUrls(data);
      setCurrentPage(pageToFetch);
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Failed to delete URL.');
    } finally {
      setLoading(false);  // ← Add
  }
  }, [fetchAll, currentPage]); 

  const clearLastCreated = useCallback(() => setLastCreated(null), []);
  
  const onPageChange = useCallback(async (page: number) => fetchAll(page), [fetchAll]);
  
  return { urlListResponse, loading, error, lastCreated, shorten, deleteUrl, clearLastCreated, onPageChange };
}
