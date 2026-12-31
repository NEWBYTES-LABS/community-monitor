import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { act, fireEvent, render, screen } from '@testing-library/react';
import { I18nextProvider } from 'react-i18next';

import i18n from '../i18n';

async function loadAddressSearch(country = '') {
  vi.resetModules();
  window.__APP_CONFIG__ = {
    VITE_MAPBOX_ACCESS_TOKEN: 'pk.test-token',
    VITE_MAP_COUNTRY: country,
  };
  const { AddressSearch } = await import('./AddressSearch');
  return AddressSearch;
}

describe('AddressSearch', () => {
  const fetchMock = vi.fn<typeof fetch>();

  beforeEach(() => {
    vi.useFakeTimers();
    vi.stubGlobal('fetch', fetchMock);
    fetchMock.mockReset();
  });

  afterEach(() => {
    vi.useRealTimers();
    vi.unstubAllGlobals();
    delete window.__APP_CONFIG__;
    vi.resetModules();
  });

  it('omits country parameter when VITE_MAP_COUNTRY is empty', async () => {
    fetchMock.mockResolvedValue({
      json: async () => ({
        features: [{ id: '1', place_name: 'Main St', center: [-100, 25] }],
      }),
    } as Response);

    const AddressSearch = await loadAddressSearch('');
    render(
      <I18nextProvider i18n={i18n}>
        <AddressSearch onSelect={vi.fn()} />
      </I18nextProvider>,
    );

    const input = screen.getByRole('combobox');
    fireEvent.change(input, { target: { value: 'Main' } });
    await act(async () => {
      await vi.advanceTimersByTimeAsync(350);
    });

    expect(fetchMock).toHaveBeenCalledTimes(1);
    const url = String(fetchMock.mock.calls[0][0]);
    expect(url).not.toContain('&country=');
  });

  it('encodes comma-separated country codes without encoding commas', async () => {
    fetchMock.mockResolvedValue({
      json: async () => ({ features: [] }),
    } as Response);

    const AddressSearch = await loadAddressSearch('mx, us');
    render(
      <I18nextProvider i18n={i18n}>
        <AddressSearch onSelect={vi.fn()} />
      </I18nextProvider>,
    );

    const input = screen.getByRole('combobox');
    fireEvent.change(input, { target: { value: 'Main' } });
    await act(async () => {
      await vi.advanceTimersByTimeAsync(350);
    });

    expect(fetchMock).toHaveBeenCalledTimes(1);
    const url = String(fetchMock.mock.calls[0][0]);
    expect(url).toContain('&country=mx,us');
  });

  it('skips fetch for short queries and handles keyboard selection', async () => {
    const onSelect = vi.fn();
    fetchMock.mockResolvedValue({
      json: async () => ({
        features: [
          { id: '1', place_name: 'First Place', center: [-100, 25] },
          { id: '2', place_name: 'Second Place', center: [-101, 26] },
        ],
      }),
    } as Response);

    const AddressSearch = await loadAddressSearch('mx');
    render(
      <I18nextProvider i18n={i18n}>
        <AddressSearch onSelect={onSelect} />
      </I18nextProvider>,
    );

    const input = screen.getByRole('combobox');
    fireEvent.change(input, { target: { value: 'ab' } });
    await act(async () => {
      await vi.advanceTimersByTimeAsync(350);
    });
    expect(fetchMock).not.toHaveBeenCalled();

    fireEvent.change(input, { target: { value: 'Place' } });
    await act(async () => {
      await vi.advanceTimersByTimeAsync(350);
    });

    expect(screen.getByRole('listbox')).toBeInTheDocument();
    fireEvent.keyDown(input, { key: 'ArrowDown' });
    fireEvent.keyDown(input, { key: 'ArrowDown' });
    fireEvent.keyDown(input, { key: 'Enter' });

    expect(onSelect).toHaveBeenCalledWith({ lat: 26, lng: -101 });
  });

  it('clears results gracefully when fetch fails or outside click occurs', async () => {
    fetchMock.mockRejectedValueOnce(new Error('network error'));
    const AddressSearch = await loadAddressSearch('');
    render(
      <I18nextProvider i18n={i18n}>
        <div>
          <button type="button">Outside</button>
          <AddressSearch onSelect={vi.fn()} />
        </div>
      </I18nextProvider>,
    );

    const input = screen.getByRole('combobox');
    fireEvent.change(input, { target: { value: 'Main' } });
    await act(async () => {
      await vi.advanceTimersByTimeAsync(350);
    });
    expect(screen.queryByRole('listbox')).not.toBeInTheDocument();

    fetchMock.mockResolvedValueOnce({
      json: async () => ({
        features: [{ id: '1', place_name: 'Main St', center: [-100, 25] }],
      }),
    } as Response);
    fireEvent.change(input, { target: { value: 'Main St' } });
    await act(async () => {
      await vi.advanceTimersByTimeAsync(350);
    });
    expect(screen.getByRole('listbox')).toBeInTheDocument();

    fireEvent.mouseDown(screen.getByRole('button', { name: 'Outside' }));
    expect(screen.queryByRole('listbox')).not.toBeInTheDocument();
  });
});
