import { useEffect, useMemo, useRef, useState } from 'react';
import { useQuery } from '@tanstack/react-query';
import { useTranslation } from 'react-i18next';
import Map, {
  AttributionControl,
  Marker,
  type MapMouseEvent,
  type MapRef,
} from 'react-map-gl/mapbox';
import type { GeoJSONSource } from 'mapbox-gl';
import type { Point } from 'geojson';
import { Layers, MapPin, Plus, X } from 'lucide-react';
import 'mapbox-gl/dist/mapbox-gl.css';

import { apiFetch } from '../api/client';
import { Modal } from '../components/Modal';
import { useModal } from '../components/modal-context';
import { Select } from '../components/Select';
import { useTheme } from '../theme/theme-context';
import { config } from '../config';
import { AddressSearch } from '../map/AddressSearch';
import { CategoryIcon } from '../map/CategoryIcon';
import { ClusteredMarkers } from '../map/ClusteredMarkers';
import { HeatmapLayer } from '../map/HeatmapLayer';
import { MapStats } from '../map/MapStats';
import { ReportForm } from '../map/ReportForm';
import { ReportPopup } from '../map/ReportPopup';
import { ReportZones } from '../map/ReportZones';
import { ZonePolygons } from '../map/ZonePolygons';
import { ZonePopup } from '../map/ZonePopup';
import type { Category, MapPoint, PublicReport, ReportZone, ZoneFeature } from '../map/types';
import { NEW_REPORT_EVENT, consumeNewReportRequest } from '../map/reportLaunch';

function categoryUrl(path: string, cat: string | null): string {
  return cat ? `${path}?category=${cat}` : path;
}

function getMapCursor(creating: boolean, pinHover: boolean): string {
  if (creating) return 'crosshair';
  if (pinHover) return 'pointer';
  return 'grab';
}

export function MapPage() {
  const { t, i18n } = useTranslation();
  const { theme } = useTheme();
  const { openModal, closeModal } = useModal();

  const [category, setCategory] = useState<string | null>(null);
  const [provider, setProvider] = useState('');
  const [creating, setCreating] = useState(false);
  const [picked, setPicked] = useState<{ lat: number; lng: number } | null>(null);
  const [selectedId, setSelectedId] = useState<string | null>(null);
  const [selectedZone, setSelectedZone] = useState<{
    id: number;
    position: { lat: number; lng: number };
  } | null>(null);
  const [pinHover, setPinHover] = useState(false);
  const [outOfArea, setOutOfArea] = useState(false);
  const mapRef = useRef<MapRef>(null);

  const { data: categories } = useQuery({
    queryKey: ['categories'],
    queryFn: () => apiFetch<Category[]>('/public/categories'),
    staleTime: 300_000,
  });

  const reportParams = new URLSearchParams();
  if (category) reportParams.set('category', category);
  if (provider && category === 'internet') reportParams.set('provider', provider);
  const { data: reports } = useQuery({
    queryKey: ['public-reports', category, provider],
    queryFn: () => apiFetch<PublicReport[]>(`/public/reports?${reportParams}`),
  });

  const { data: internetReports } = useQuery({
    queryKey: ['public-reports', 'internet'],
    queryFn: () => apiFetch<PublicReport[]>('/public/reports?category=internet'),
    enabled: category === 'internet',
  });

  const { data: points } = useQuery({
    queryKey: ['map-points', category],
    queryFn: () => apiFetch<MapPoint[]>(categoryUrl('/public/map/points', category)),
  });

  const { data: zones } = useQuery({
    queryKey: ['map-zones'],
    queryFn: () => apiFetch<ZoneFeature[]>('/public/map/zones'),
  });

  const { data: reportZones } = useQuery({
    queryKey: ['report-zones', category],
    queryFn: () => apiFetch<ReportZone[]>(categoryUrl('/public/map/report-zones', category)),
  });

  const selected = reports?.find((r) => r.id === selectedId) ?? null;
  const selectedZoneData = zones?.find((z) => z.id === selectedZone?.id) ?? null;

  const providers = useMemo(
    () => [
      ...new Set((internetReports ?? []).map((r) => r.provider).filter((p): p is string => !!p)),
    ],
    [internetReports],
  );

  const inServiceArea = (p: { lat: number; lng: number }) => {
    const b = config.map.bounds;
    return p.lat >= b.south && p.lat <= b.north && p.lng >= b.west && p.lng <= b.east;
  };

  const resetPick = () => {
    setCreating(false);
    setPicked(null);
    setOutOfArea(false);
  };

  const startCreate = () => {
    setCreating(true);
    setPicked(null);
    setOutOfArea(false);
  };

  useEffect(() => {
    queueMicrotask(() => {
      if (consumeNewReportRequest()) startCreate();
    });
    const onNewReport = () => {
      consumeNewReportRequest();
      startCreate();
    };
    window.addEventListener(NEW_REPORT_EVENT, onNewReport);
    return () => window.removeEventListener(NEW_REPORT_EVENT, onNewReport);
  }, []);

  const openReportAt = (position: { lat: number; lng: number }) => {
    if (!categories) return;
    setPicked(position);
    setCreating(false);
    openModal(
      <Modal title={t('report.new')} wide>
        <ReportForm
          categories={categories}
          position={position}
          onRepick={() => {
            closeModal();
            startCreate();
          }}
          onSubmitted={(reportId) => {
            setSelectedId(reportId);
            mapRef.current?.easeTo({
              center: [position.lng, position.lat],
              zoom: Math.max(mapRef.current?.getZoom() ?? 0, 15),
            });
          }}
        />
      </Modal>,
      resetPick,
    );
  };

  const onMapClick = (e: MapMouseEvent) => {
    if (creating) {
      pickLocation(e);
      return;
    }
    const feature = e.features?.[0];
    if (!feature) {
      setSelectedId(null);
      setSelectedZone(null);
      return;
    }
    if (feature.layer?.id === 'zones-fill') {
      setSelectedId(null);
      setSelectedZone({
        id: feature.properties?.id,
        position: { lat: e.lngLat.lat, lng: e.lngLat.lng },
      });
      return;
    }
    if (feature.properties?.cluster) {
      const map = mapRef.current?.getMap();
      const { coordinates } = feature.geometry as Point;
      const source = map?.getSource('reports') as GeoJSONSource | undefined;
      source?.getClusterExpansionZoom(feature.properties.cluster_id, (err, zoom) => {
        if (!err && zoom != null)
          map?.easeTo({ center: { lng: coordinates[0], lat: coordinates[1] }, zoom });
      });
      return;
    }
    const id = feature.properties?.id;
    const report = id ? reports?.find((r) => r.id === id) : undefined;
    setSelectedId(report?.id ?? null);
    setSelectedZone(null);
  };

  const pickLocation = (e: MapMouseEvent) => {
    if (!creating) return;
    const position = { lat: e.lngLat.lat, lng: e.lngLat.lng };
    if (!inServiceArea(position)) {
      setOutOfArea(true);
      return;
    }
    openReportAt(position);
  };

  const pickAddress = (position: { lat: number; lng: number }) => {
    if (!inServiceArea(position)) {
      setOutOfArea(true);
      return;
    }
    mapRef.current?.flyTo({ center: [position.lng, position.lat], zoom: 16 });
    setCreating(true);
    openReportAt(position);
  };

  if (!config.mapboxAccessToken) {
    return <div className="map-placeholder">{t('map.noApiKey')}</div>;
  }

  return (
    <section className="map-page">
      <div className="map-container">
        <div className="map-toolbar">
          <div className="filter-chips">
            <button
              className={category === null ? 'chip active' : 'chip'}
              onClick={() => {
                setCategory(null);
                setProvider('');
              }}
            >
              <Layers size={15} aria-hidden="true" />
              {t('filters.all')}
            </button>
            {categories?.map((c) => (
              <button
                key={c.key}
                className={category === c.key ? 'chip active' : 'chip'}
                onClick={() => {
                  setCategory(c.key);
                  setProvider('');
                }}
              >
                <CategoryIcon category={c.key} size={18} />
                {c.names[i18n.language] ?? c.names.es ?? c.key}
              </button>
            ))}
          </div>
          {category === 'internet' && providers.length > 0 && (
            <Select
              ariaLabel={t('form.provider')}
              value={provider}
              onChange={setProvider}
              options={[
                { value: '', label: t('filters.allProviders') },
                ...providers.map((p) => ({ value: p, label: p })),
              ]}
            />
          )}
        </div>
        <Map
          ref={mapRef}
          mapboxAccessToken={config.mapboxAccessToken}
          attributionControl={false}
          initialViewState={{
            latitude: config.map.defaultLat,
            longitude: config.map.defaultLng,
            zoom: config.map.defaultZoom,
          }}
          maxBounds={[
            [config.map.bounds.west, config.map.bounds.south],
            [config.map.bounds.east, config.map.bounds.north],
          ]}
          minZoom={config.map.minZoom}
          maxZoom={config.map.maxZoom}
          mapStyle={
            theme === 'dark'
              ? 'mapbox://styles/mapbox/dark-v11'
              : 'mapbox://styles/mapbox/streets-v12'
          }
          cursor={getMapCursor(creating, pinHover)}
          interactiveLayerIds={['report-points', 'report-clusters', 'zones-fill']}
          onClick={onMapClick}
          onMouseMove={(e) => setPinHover(!!e.features?.length)}
        >
          <AttributionControl position="bottom-left" />
          <ZonePolygons zones={zones ?? []} />
          <ReportZones zones={reportZones ?? []} />
          <HeatmapLayer points={points ?? []} />
          <ClusteredMarkers reports={reports ?? []} />
          {picked && (
            <Marker latitude={picked.lat} longitude={picked.lng} anchor="bottom">
              <div className="map-picked-marker" aria-hidden="true">
                <MapPin size={16} strokeWidth={2.25} />
              </div>
            </Marker>
          )}
          {selected && (
            <ReportPopup
              report={selected}
              categories={categories}
              onClose={() => setSelectedId(null)}
            />
          )}
          {selectedZoneData && selectedZone && (
            <ZonePopup
              zone={selectedZoneData}
              categories={categories}
              position={selectedZone.position}
              onClose={() => setSelectedZone(null)}
            />
          )}
        </Map>
        <MapStats
          reports={reports ?? []}
          categories={categories}
          active={category}
          onSelect={setCategory}
        />
        <button type="button" className="btn btn-primary fab-report" onClick={startCreate}>
          <Plus size={18} strokeWidth={2.25} aria-hidden="true" />
          {t('report.new')}
        </button>
        {creating && (
          <div className="map-hint">
            <span className="map-hint-text">
              <MapPin size={16} aria-hidden="true" />
              {outOfArea
                ? t('map.outOfArea', { locality: config.localityName })
                : t('map.pickHint')}
            </span>
            <AddressSearch onSelect={pickAddress} />
            <button type="button" className="btn btn-ghost btn-sm" onClick={resetPick}>
              <X size={14} aria-hidden="true" />
              {t('form.cancel')}
            </button>
          </div>
        )}
      </div>
    </section>
  );
}
