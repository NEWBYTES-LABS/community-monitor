import { useMemo } from 'react';
import { Layer, Source, type LayerProps } from 'react-map-gl/mapbox';
import type { FeatureCollection, Geometry } from 'geojson';

import type { ReportZone } from './types';

const outlineLayer: LayerProps = {
  id: 'report-zones-outline',
  type: 'line',
  paint: {
    'line-color': '#ea580c',
    'line-opacity': 0.8,
    'line-width': 2,
    'line-dasharray': [2, 1.5],
  },
};

const fillLayer: LayerProps = {
  id: 'report-zones-fill',
  type: 'fill',
  paint: {
    'fill-color': [
      'case',
      ['==', ['get', 'urgency'], 0],
      '#16a34a',
      ['step', ['get', 'urgency'], '#facc15', 3, '#f97316', 8, '#dc2626'],
    ],
    'fill-opacity': ['interpolate', ['linear'], ['get', 'urgency'], 0, 0.1, 8, 0.3],
  },
};

export function ReportZones({ zones }: Readonly<{ zones: ReportZone[] }>) {
  const data = useMemo<FeatureCollection<Geometry>>(
    () => ({
      type: 'FeatureCollection',
      features: zones.map((z) => ({
        type: 'Feature',
        geometry: z.geom,
        properties: {
          id: z.id,
          count: z.count,
          weightedCount: z.weightedCount,
          urgency: z.urgency,
        },
      })),
    }),
    [zones],
  );

  return (
    <Source id="report-zones" type="geojson" data={data}>
      <Layer {...fillLayer} />
      <Layer {...outlineLayer} />
    </Source>
  );
}
