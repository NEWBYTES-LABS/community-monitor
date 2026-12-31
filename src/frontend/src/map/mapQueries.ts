import type { QueryClient } from '@tanstack/react-query';

export function invalidateMapData(queryClient: QueryClient) {
  return Promise.all([
    queryClient.invalidateQueries({ queryKey: ['public-reports'] }),
    queryClient.invalidateQueries({ queryKey: ['map-points'] }),
    queryClient.invalidateQueries({ queryKey: ['map-zones'] }),
    queryClient.invalidateQueries({ queryKey: ['report-zones'] }),
    queryClient.invalidateQueries({ queryKey: ['my-reports'] }),
    queryClient.invalidateQueries({ queryKey: ['my-votes'] }),
  ]);
}
