export interface AdminReport {
  id: string;
  category: string;
  severity: string | null;
  description: string;
  provider: string | null;
  status: 'SOCIAL' | 'AUTHORITY' | 'RESOLVED';
  authorityFolio: string | null;
  isPublic: boolean;
  hiddenByAdmin: boolean;
  createdAt: string;
  lat: number;
  lng: number;
  author: { id: string; alias: string; level: number };
}

export interface AdminUser {
  id: string;
  alias: string;
  email: string | null;
  level: number;
  role: string;
  suspended: boolean;
  createdAt: string;
}

export interface AdminSeverity {
  id: number;
  category: string;
  key: string;
  names: Record<string, string>;
  sortOrder: number;
}

export interface AdminAction {
  id: string;
  targetType: 'Report' | 'User';
  targetId: string;
  action: string;
  adminId: string;
  reason: string | null;
  createdAt: string;
}

export interface AdminStats {
  reports: {
    total: number;
    last24h: number;
    last7d: number;
    hidden: number;
    byStatus: Record<string, number>;
  };
  users: { total: number; suspended: number; last7d: number };
  actions: { total: number; last7d: number };
}

export interface SeverityDraft {
  id: number | null;
  categoryKey: string;
  key: string;
  nameEs: string;
  nameEn: string;
  sortOrder: number;
}

export const EMPTY_DRAFT: SeverityDraft = {
  id: null,
  categoryKey: '',
  key: '',
  nameEs: '',
  nameEn: '',
  sortOrder: 0,
};

export const STATUSES = ['SOCIAL', 'AUTHORITY', 'RESOLVED'] as const;

export function shortId(id: string): string {
  return id.slice(0, 8);
}
