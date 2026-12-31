import { useEffect, useMemo } from 'react';
import { Layer, Source, useMap, type LayerProps } from 'react-map-gl/mapbox';
import type { FeatureCollection, Point } from 'geojson';

import { CATEGORY_META, FALLBACK_META, drawCategoryIcon } from './categoryMeta';
import type { PublicReport } from './types';

const clusterLayer: LayerProps = {
  id: 'report-clusters',
  type: 'circle',
  filter: ['has', 'point_count'],
  paint: {
    'circle-color': ['step', ['get', 'point_count'], '#b7791f', 10, '#c2570c', 50, '#b42318'],
    'circle-radius': ['step', ['get', 'point_count'], 17, 10, 21, 50, 25],
    'circle-opacity': 0.94,
    'circle-stroke-width': 2,
    'circle-stroke-color': '#ffffff',
  },
};

const clusterCountLayer: LayerProps = {
  id: 'report-cluster-count',
  type: 'symbol',
  filter: ['has', 'point_count'],
  layout: {
    'text-field': '{point_count_abbreviated}',
    'text-size': 12,
    'text-font': ['DIN Offc Pro Bold', 'Arial Unicode MS Bold'],
  },
  paint: { 'text-color': '#ffffff' },
};

const pointLayer: LayerProps = {
  id: 'report-points',
  type: 'symbol',
  filter: ['!', ['has', 'point_count']],
  layout: {
    'icon-image': [
      'match',
      ['get', 'category'],
      'electricity',
      'cat-electricity',
      'water',
      'cat-water',
      'internet',
      'cat-internet',
      'roads',
      'cat-roads',
      'animals',
      'cat-animals',
      'cat-other',
    ],
    'icon-anchor': 'bottom',
    'icon-allow-overlap': true,
    'icon-ignore-placement': true,
  },
};

export function ClusteredMarkers({ reports }: Readonly<{ reports: PublicReport[] }>) {
  const { current: mapRef } = useMap();

  useEffect(() => {
    const map = mapRef?.getMap();
    if (!map) return;
    let cancelled = false;
    const register = () => {
      if (!map.isStyleLoaded()) return;
      const sprites = { ...CATEGORY_META, other: FALLBACK_META };
      for (const [key, meta] of Object.entries(sprites)) {
        const id = `cat-${key}`;
        if (map.hasImage(id)) continue;
        void drawCategoryIcon(meta.color, meta.node).then((img) => {
          if (!cancelled && !map.hasImage(id)) map.addImage(id, img, { pixelRatio: 2 });
        });
      }
    };
    register();
    map.on('load', register);
    map.on('styledata', register);
    map.on('styleimagemissing', register);
    return () => {
      cancelled = true;
      map.off('load', register);
      map.off('styledata', register);
      map.off('styleimagemissing', register);
    };
  }, [mapRef]);

  const data = useMemo<FeatureCollection<Point>>(
    () => ({
      type: 'FeatureCollection',
      features: reports.map((r) => ({
        type: 'Feature',
        geometry: { type: 'Point', coordinates: [r.lng, r.lat] },
        properties: { id: r.id, category: r.category, title: `${r.category}: ${r.description}` },
      })),
    }),
    [reports],
  );

  return (
    <Source id="reports" type="geojson" data={data} cluster clusterMaxZoom={14} clusterRadius={50}>
      <Layer {...clusterLayer} />
      <Layer {...clusterCountLayer} />
      <Layer {...pointLayer} />
    </Source>
  );
}
