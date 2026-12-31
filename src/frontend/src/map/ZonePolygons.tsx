import { useMemo } from 'react';
import { Layer, Source, type LayerProps } from 'react-map-gl/mapbox';
import type { FeatureCollection, MultiPolygon } from 'geojson';

import type { ZoneFeature } from './types';

const outlineLayer: LayerProps = {
  id: 'zones-outline',
  type: 'line',
  paint: { 'line-color': '#334155', 'line-opacity': 0.6, 'line-width': 1 },
};

const fillLayer: LayerProps = {
  id: 'zones-fill',
  type: 'fill',
  filter: ['>=', ['get', 'count'], 2],
  paint: {
    'fill-color': [
      'case',
      ['==', ['get', 'urgency'], 0],
      '#16a34a',
      ['step', ['get', 'urgency'], '#facc15', 3, '#f97316', 8, '#dc2626'],
    ],
    'fill-opacity': ['interpolate', ['linear'], ['get', 'urgency'], 0, 0.15, 8, 0.55],
  },
};

export function ZonePolygons({ zones }: Readonly<{ zones: ZoneFeature[] }>) {
  const data = useMemo<FeatureCollection<MultiPolygon>>(
    () => ({
      type: 'FeatureCollection',
      features: zones.map((z) => ({
        type: 'Feature',
        geometry: { type: 'MultiPolygon', coordinates: z.geom.coordinates },
        properties: {
          id: z.id,
          name: z.name,
          count: z.count,
          weightedCount: z.weightedCount,
          urgency: z.urgency,
        },
      })),
    }),
    [zones],
  );

  return (
    <Source id="zones" type="geojson" data={data}>
      <Layer {...fillLayer} />
      <Layer {...outlineLayer} />
    </Source>
  );
}
