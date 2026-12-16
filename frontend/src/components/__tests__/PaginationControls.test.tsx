import { render, screen, fireEvent, within } from '@testing-library/react';
import { describe, it, expect, vi, beforeEach } from 'vitest';
import App from '../../App';

// Mock the hook
vi.mock('../../hooks/useUrlShortener', () => ({
  useUrlShortener: vi.fn(),
}));

import * as useUrlShortenerModule from '../../hooks/useUrlShortener';

const mockUseUrlShortener = useUrlShortenerModule.useUrlShortener as ReturnType<typeof vi.fn>;

const mockUrlListResponse = {
  totalCount: 25,
  page: 1,
  pageSize: 10,
  items: [
    { alias: 'abc', fullUrl: 'https://example.com', shortUrl: 'http://host/abc' },
    { alias: 'def', fullUrl: 'https://google.com', shortUrl: 'http://host/def' },
  ],
};

describe('Pagination Controls', () => {
  beforeEach(() => {
    mockUseUrlShortener.mockReturnValue({
      urlListResponse: mockUrlListResponse,
      loading: false,
      error: null,
      lastCreated: null,
      shorten: vi.fn(),
      deleteUrl: vi.fn(),
      clearLastCreated: vi.fn(),
      onPageChange: vi.fn(),
    });
  });

  it('renders pagination controls when items exist', () => {
    render(<App />);

    const paginationDiv = screen.getByRole('button', { name: 'Previous page' }).closest<HTMLDivElement>('div.pagination');
    expect(paginationDiv).toBeInTheDocument();
    if (!paginationDiv) throw new Error('Pagination controls not found');
    expect(within(paginationDiv).getByLabelText('Previous page')).toBeInTheDocument();
    expect(within(paginationDiv).getByLabelText('Next page')).toBeInTheDocument();
  });

  it('disables previous button on first page', () => {
    render(<App />);
    
    const prevButton = screen.getByLabelText('Previous page');
    expect(prevButton).toBeDisabled();
  });

  it('enables next button when not on last page', () => {
    render(<App />);
    
    const nextButton = screen.getByLabelText('Next page');
    expect(nextButton).not.toBeDisabled();
  });

  it('calls onPageChange with correct page when previous button clicked', () => {
    const onPageChange = vi.fn();
    mockUseUrlShortener.mockReturnValue({
      urlListResponse: { ...mockUrlListResponse, page: 2 },
      loading: false,
      error: null,
      lastCreated: null,
      shorten: vi.fn(),
      deleteUrl: vi.fn(),
      clearLastCreated: vi.fn(),
      onPageChange,
    });

    render(<App />);
    
    const prevButton = screen.getByLabelText('Previous page');
    fireEvent.click(prevButton);
    
    expect(onPageChange).toHaveBeenCalledWith(1);
  });

  it('calls onPageChange with correct page when next button clicked', () => {
    const onPageChange = vi.fn();
    mockUseUrlShortener.mockReturnValue({
      urlListResponse: mockUrlListResponse,
      loading: false,
      error: null,
      lastCreated: null,
      shorten: vi.fn(),
      deleteUrl: vi.fn(),
      clearLastCreated: vi.fn(),
      onPageChange,
    });

    render(<App />);
    
    const nextButton = screen.getByLabelText('Next page');
    fireEvent.click(nextButton);
    
    expect(onPageChange).toHaveBeenCalledWith(2);
  });

  it('disables next button on last page', () => {
    mockUseUrlShortener.mockReturnValue({
      urlListResponse: { ...mockUrlListResponse, page: 3, totalCount: 25 },
      loading: false,
      error: null,
      lastCreated: null,
      shorten: vi.fn(),
      deleteUrl: vi.fn(),
      clearLastCreated: vi.fn(),
      onPageChange: vi.fn(),
    });

    render(<App />);
    
    const nextButton = screen.getByLabelText('Next page');
    expect(nextButton).toBeDisabled();
  });

  it('shows correct page info', () => {
    mockUseUrlShortener.mockReturnValue({
      urlListResponse: { ...mockUrlListResponse, page: 2, totalCount: 100, pageSize: 10 },
      loading: false,
      error: null,
      lastCreated: null,
      shorten: vi.fn(),
      deleteUrl: vi.fn(),
      clearLastCreated: vi.fn(),
      onPageChange: vi.fn(),
    });

    render(<App />);
    
    const prevButton = screen.getByLabelText('Previous page');
    const paginationDiv = prevButton.closest('.pagination');
    expect(paginationDiv?.textContent).toMatch(/2.*10/);
  });

  it('disables pagination buttons during loading', () => {
    const onPageChange = vi.fn();
    mockUseUrlShortener.mockReturnValue({
      urlListResponse: mockUrlListResponse,
      loading: true,
      error: null,
      lastCreated: null,
      shorten: vi.fn(),
      deleteUrl: vi.fn(),
      clearLastCreated: vi.fn(),
      onPageChange,
    });

    render(<App />);
    
    const prevButton = screen.getByLabelText('Previous page');
    const nextButton = screen.getByLabelText('Next page');
    
    expect(prevButton).toBeDisabled();
    expect(nextButton).toBeDisabled();
  });

  it('does not render pagination when no items exist', () => {
    mockUseUrlShortener.mockReturnValue({
      urlListResponse: {
        totalCount: 0,
        page: 1,
        pageSize: 10,
        items: [],
      },
      loading: false,
      error: null,
      lastCreated: null,
      shorten: vi.fn(),
      deleteUrl: vi.fn(),
      clearLastCreated: vi.fn(),
      onPageChange: vi.fn(),
    });

    render(<App />);
    
    expect(screen.queryByLabelText('Previous page')).not.toBeInTheDocument();
    expect(screen.queryByLabelText('Next page')).not.toBeInTheDocument();
  });

  it('does not render pagination when urlListResponse is undefined', () => {
    mockUseUrlShortener.mockReturnValue({
      urlListResponse: undefined,
      loading: false,
      error: null,
      lastCreated: null,
      shorten: vi.fn(),
      deleteUrl: vi.fn(),
      clearLastCreated: vi.fn(),
      onPageChange: vi.fn(),
    });

    render(<App />);
    
    expect(screen.queryByLabelText('Previous page')).not.toBeInTheDocument();
    expect(screen.queryByLabelText('Next page')).not.toBeInTheDocument();
  });

  it('calculates total pages correctly', () => {
    mockUseUrlShortener.mockReturnValue({
      urlListResponse: { ...mockUrlListResponse, totalCount: 55, pageSize: 10 },
      loading: false,
      error: null,
      lastCreated: null,
      shorten: vi.fn(),
      deleteUrl: vi.fn(),
      clearLastCreated: vi.fn(),
      onPageChange: vi.fn(),
    });

    render(<App />);
    
    const prevButton = screen.getByLabelText('Previous page');
    const paginationDiv = prevButton.closest('.pagination');
    // 55 total / 10 per page = 5.5 → 6 pages
    expect(paginationDiv?.textContent).toMatch(/1.*6/);
  });
});
