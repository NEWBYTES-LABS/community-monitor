import type { CSSProperties } from 'react';
import { categoryMeta } from './categoryMeta';

export function CategoryIcon({
  category,
  size = 20,
}: Readonly<{ category: string; size?: number }>) {
  const meta = categoryMeta(category);
  const Icon = meta.icon;
  return (
    <span
      className="cat-icon"
      style={
        {
          width: size,
          height: size,
          '--cat-color': meta.color,
        } as CSSProperties
      }
      aria-hidden="true"
    >
      <Icon size={Math.round(size * 0.62)} strokeWidth={2.25} />
    </span>
  );
}
