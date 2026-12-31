import {
  Zap,
  Droplet,
  Wifi,
  Construction,
  PawPrint,
  CircleAlert,
  type LucideIcon,
} from 'lucide-react';
import {
  Zap as ZapNode,
  Droplet as DropletNode,
  Wifi as WifiNode,
  Construction as ConstructionNode,
  PawPrint as PawPrintNode,
  CircleAlert as CircleAlertNode,
  type IconNode,
} from 'lucide';

export interface CategoryMeta {
  color: string;
  icon: LucideIcon;
  node: IconNode;
}

export const CATEGORY_META: Record<string, CategoryMeta> = {
  electricity: { color: '#b7791f', icon: Zap, node: ZapNode },
  water: { color: '#1f6fb2', icon: Droplet, node: DropletNode },
  internet: { color: '#6b5b95', icon: Wifi, node: WifiNode },
  roads: { color: '#c2570c', icon: Construction, node: ConstructionNode },
  animals: { color: '#2f7d4f', icon: PawPrint, node: PawPrintNode },
};

export const FALLBACK_META: CategoryMeta = {
  color: '#5f6368',
  icon: CircleAlert,
  node: CircleAlertNode,
};

export function categoryMeta(category: string) {
  return CATEGORY_META[category] ?? FALLBACK_META;
}

function iconNodeToSvg(node: IconNode, color: string, size: number): string {
  const children = node
    .map(([tag, attrs]) => {
      const attrStr = Object.entries(attrs)
        .map(([k, v]) => `${k}="${String(v)}"`)
        .join(' ');
      return `<${tag} ${attrStr}/>`;
    })
    .join('');
  return `<svg xmlns="http://www.w3.org/2000/svg" width="${size}" height="${size}" viewBox="0 0 24 24" fill="none" stroke="${color}" stroke-width="2.25" stroke-linecap="round" stroke-linejoin="round">${children}</svg>`;
}

function tracePinPath(ctx: CanvasRenderingContext2D) {
  const left = 8;
  const right = 56;
  const top = 4;
  const bottom = 48;
  const r = 10;
  const tipX = 32;
  const tipY = 60;

  ctx.beginPath();
  ctx.moveTo(left + r, top);
  ctx.lineTo(right - r, top);
  ctx.quadraticCurveTo(right, top, right, top + r);
  ctx.lineTo(right, bottom - r);
  ctx.quadraticCurveTo(right, bottom, right - r, bottom);
  ctx.lineTo(tipX + 7, bottom);
  ctx.lineTo(tipX, tipY);
  ctx.lineTo(tipX - 7, bottom);
  ctx.lineTo(left + r, bottom);
  ctx.quadraticCurveTo(left, bottom, left, bottom - r);
  ctx.lineTo(left, top + r);
  ctx.quadraticCurveTo(left, top, left + r, top);
  ctx.closePath();
}

export async function drawCategoryIcon(color: string, node: IconNode): Promise<ImageData> {
  const size = 64;
  const canvas = document.createElement('canvas');
  canvas.width = size;
  canvas.height = size;
  const ctx = canvas.getContext('2d');
  if (!ctx) return new ImageData(size, size);

  ctx.lineJoin = 'round';
  ctx.lineCap = 'round';

  tracePinPath(ctx);
  ctx.fillStyle = color;
  ctx.fill();

  ctx.lineWidth = 4;
  ctx.strokeStyle = '#ffffff';
  ctx.stroke();

  ctx.lineWidth = 1.25;
  ctx.strokeStyle = 'rgba(28, 28, 26, 0.35)';
  ctx.stroke();

  try {
    const iconSize = 26;
    const img = new Image();
    img.src = `data:image/svg+xml;charset=utf-8,${encodeURIComponent(iconNodeToSvg(node, '#ffffff', iconSize))}`;
    await img.decode();
    ctx.drawImage(img, (size - iconSize) / 2, 4 + (44 - iconSize) / 2, iconSize, iconSize);
  } catch {
    // ignore decode errors
  }

  return ctx.getImageData(0, 0, size, size);
}
