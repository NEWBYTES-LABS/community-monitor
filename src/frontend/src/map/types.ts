export interface PublicReport {
  id: string;
  category: string;
  severity: string | null;
  lat: number;
  lng: number;
  description: string;
  provider: string | null;
  status: string;
  confirms: number;
  denies: number;
  createdAt: string;
  updatedAt: string;
}

export interface MapPoint {
  category: string;
  lat: number;
  lng: number;
  weight: number;
}

export interface ZoneFeature {
  id: number;
  name: string;
  count: number;
  weightedCount: number;
  openCount: number;
  resolvedCount: number;
  urgency: number;
  byCategory: Record<string, number>;
  geom: { type: 'MultiPolygon'; coordinates: number[][][][] };
}

export interface ReportZone {
  id: number;
  count: number;
  weightedCount: number;
  urgency: number;
  geom:
    | { type: 'Polygon'; coordinates: number[][][] }
    | { type: 'MultiPolygon'; coordinates: number[][][][] };
}

export interface SeverityOption {
  key: string;
  names: Record<string, string>;
}

export interface ReportTemplate {
  key: string;
  title: Record<string, string>;
  description: Record<string, string>;
  severity: string | null;
}

export interface Category {
  key: string;
  names: Record<string, string>;
  severities: SeverityOption[];
  templates: ReportTemplate[];
}

export function severityLabel(
  categories: Category[] | undefined,
  category: string,
  severity: string | null,
  language: string,
): string | null {
  if (!severity) return null;
  const option = categories
    ?.find((c) => c.key === category)
    ?.severities.find((s) => s.key === severity);
  return option ? (option.names[language] ?? option.names.es ?? option.key) : severity;
}
