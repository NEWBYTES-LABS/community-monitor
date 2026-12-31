import { useEffect, useRef, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { Search } from 'lucide-react';

import { Spinner } from '../components/Spinner';
import { config } from '../config';

interface GeocodeFeature {
  id: string;
  place_name: string;
  center: [number, number];
}

interface Props {
  onSelect: (position: { lat: number; lng: number }) => void;
}

export function AddressSearch({ onSelect }: Readonly<Props>) {
  const { t, i18n } = useTranslation();
  const [query, setQuery] = useState('');
  const [results, setResults] = useState<GeocodeFeature[]>([]);
  const [active, setActive] = useState(-1);
  const [loading, setLoading] = useState(false);
  const rootRef = useRef<HTMLDivElement>(null);
  const abortRef = useRef<AbortController | null>(null);

  useEffect(() => {
    const q = query.trim();
    if (q.length < 3) return;
    const timer = setTimeout(async () => {
      const controller = new AbortController();
      abortRef.current?.abort();
      abortRef.current = controller;
      setLoading(true);
      try {
        const countries = config.map.country
          .split(',')
          .map((c) => c.trim())
          .filter(Boolean)
          .map((c) => encodeURIComponent(c))
          .join(',');
        const countryParam = countries ? `&country=${countries}` : '';
        const res = await fetch(
          `https://api.mapbox.com/geocoding/v5/mapbox.places/${encodeURIComponent(q)}.json` +
            `?access_token=${config.mapboxAccessToken}&limit=5&language=${i18n.language}` +
            `&types=address,place,locality,neighborhood,poi` +
            countryParam +
            `&bbox=${config.map.bounds.west},${config.map.bounds.south},${config.map.bounds.east},${config.map.bounds.north}` +
            `&proximity=${config.map.defaultLng},${config.map.defaultLat}`,
          { signal: controller.signal },
        );
        const data = (await res.json()) as { features?: GeocodeFeature[] };
        setResults(data.features ?? []);
        setActive(-1);
      } catch {
        if (!controller.signal.aborted) setResults([]);
      } finally {
        if (!controller.signal.aborted) setLoading(false);
      }
    }, 300);
    return () => clearTimeout(timer);
  }, [query, i18n.language]);

  useEffect(() => {
    if (results.length === 0) return;
    const onDown = (e: MouseEvent) => {
      if (rootRef.current && !rootRef.current.contains(e.target as Node)) setResults([]);
    };
    document.addEventListener('mousedown', onDown);
    return () => document.removeEventListener('mousedown', onDown);
  }, [results.length]);

  const pick = (f: GeocodeFeature) => {
    setQuery('');
    setResults([]);
    setLoading(false);
    onSelect({ lat: f.center[1], lng: f.center[0] });
  };

  const onKeyDown = (e: React.KeyboardEvent) => {
    switch (e.key) {
      case 'ArrowDown':
        e.preventDefault();
        setActive((a) => Math.min(a + 1, results.length - 1));
        break;
      case 'ArrowUp':
        e.preventDefault();
        setActive((a) => Math.max(a - 1, 0));
        break;
      case 'Enter':
        e.preventDefault();
        if (active >= 0) pick(results[active]);
        else if (results.length > 0) pick(results[0]);
        break;
      case 'Escape':
        e.stopPropagation();
        setResults([]);
        break;
    }
  };

  return (
    <div ref={rootRef} className="address-search">
      <div className="address-search-box">
        <Search size={14} className="address-search-icon" aria-hidden="true" />
        <input
          type="search"
          className="address-search-input"
          placeholder={t('map.searchAddress')}
          value={query}
          onChange={(e) => {
            setQuery(e.target.value);
            if (e.target.value.trim().length < 3) {
              abortRef.current?.abort();
              setLoading(false);
              setResults([]);
              setActive(-1);
            }
          }}
          onKeyDown={onKeyDown}
          role="combobox"
          aria-controls="address-search-results"
          aria-expanded={results.length > 0}
          aria-busy={loading}
          aria-label={t('map.searchAddress')}
        />
        {loading && <Spinner size={14} className="address-search-spinner" />}
      </div>
      {results.length > 0 && (
        <ul
          id="address-search-results"
          className="select-list address-search-results"
          role="listbox"
        >
          {results.map((f, i) => (
            <li
              key={f.id}
              role="option"
              aria-selected={i === active}
              className={`select-option${i === active ? ' active' : ''}`}
              onMouseEnter={() => setActive(i)}
              onMouseDown={(e) => {
                e.preventDefault();
                pick(f);
              }}
            >
              {f.place_name}
            </li>
          ))}
        </ul>
      )}
    </div>
  );
}
