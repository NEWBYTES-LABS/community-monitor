import { useMemo } from 'react';
import { Layer, Source, type LayerProps } from 'react-map-gl/mapbox';
import type { FeatureCollection, Point } from 'geojson';

import type { MapPoint } from './types';

const heatLayer: LayerProps = {
  id: 'reports-heat-layer',
  type: 'heatmap',
  maxzoom: 15,
  paint: {
    'heatmap-weight': [
      'interpolate',
      ['linear'],
      ['coalesce', ['to-number', ['get', 'weight']], 0],
      0,
      0,
      3,
      1,
    ],
    'heatmap-color': [
      'interpolate',
      ['linear'],
      ['heatmap-density'],
      0,
      'rgba(34,197,94,0)',
      0.2,
      'rgba(74,222,128,0.55)',
      0.4,
      'rgba(250,204,21,0.7)',
      0.65,
      'rgba(249,115,22,0.8)',
      0.85,
      'rgba(239,68,68,0.9)',
      1,
      'rgba(185,28,28,0.95)',
    ],
    'heatmap-intensity': ['interpolate', ['linear'], ['zoom'], 0, 1, 15, 3],
    'heatmap-radius': ['interpolate', ['linear'], ['zoom'], 0, 4, 13, 28],
    'heatmap-opacity': 0.55,
  },
};

export function HeatmapLayer({ points }: Readonly<{ points: MapPoint[] }>) {
  const data = useMemo<FeatureCollection<Point>>(
    () => ({
      type: 'FeatureCollection',
      features: points.map((p) => ({
        type: 'Feature',
        geometry: { type: 'Point', coordinates: [p.lng, p.lat] },
        properties: { weight: p.weight },
      })),
    }),
    [points],
  );

  return (
    <Source id="reports-heat" type="geojson" data={data}>
      <Layer {...heatLayer} />
    </Source>
  );
}
