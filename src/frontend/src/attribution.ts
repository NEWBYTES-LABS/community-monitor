export const UPSTREAM_ATTRIBUTION = {
  projectName: 'Community Monitor',
  authorName: 'Newbytes Labs',
  repoUrl: 'https://github.com/NEWBYTES-LABS/community-monitor',
  authorUrl: 'https://newbyteslabs.com',
  licenseName: 'AGPL-3.0',
  licenseUrl: 'https://github.com/NEWBYTES-LABS/community-monitor/blob/main/LICENSE',
} as const;

export function safeExternalUrl(url: string): string | undefined {
  const trimmed = url.trim();
  if (trimmed === '') return undefined;
  try {
    const parsed = new URL(trimmed);
    if (parsed.protocol === 'https:' || parsed.protocol === 'http:') {
      return parsed.href;
    }
    return undefined;
  } catch {
    return undefined;
  }
}

const SAME_ORIGIN_BASE = 'https://same-origin.invalid';

export function safeAssetUrl(url: string): string | undefined {
  const trimmed = url.trim();
  if (trimmed === '') return undefined;
  if (trimmed.startsWith('/') && !trimmed.startsWith('//') && !trimmed.includes('\\')) {
    try {
      const parsed = new URL(trimmed, SAME_ORIGIN_BASE);
      return parsed.origin === SAME_ORIGIN_BASE
        ? `${parsed.pathname}${parsed.search}${parsed.hash}`
        : undefined;
    } catch {
      return undefined;
    }
  }
  return safeExternalUrl(trimmed);
}
