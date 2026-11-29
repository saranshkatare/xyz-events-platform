import React from 'react';

interface StatusBadgeProps {
  status: string;
}

export const StatusBadge: React.FC<StatusBadgeProps> = ({ status }) => {
  const normalized = status.toLowerCase();

  let styles = 'bg-slate-100 text-slate-700 border-slate-200';

  if (normalized === 'confirmed' || normalized === 'published' || normalized === 'attended') {
    styles = 'bg-emerald-50 text-emerald-800 border-emerald-200';
  } else if (normalized === 'waitlisted' || normalized === 'draft') {
    styles = 'bg-amber-50 text-amber-800 border-amber-200';
  } else if (normalized === 'cancelled' || normalized === 'full' || normalized === 'inactive') {
    styles = 'bg-rose-50 text-rose-800 border-rose-200';
  } else if (normalized === 'completed') {
    styles = 'bg-blue-50 text-blue-800 border-blue-200';
  }

  return (
    <span className={`inline-flex items-center px-2 py-0.5 rounded text-xs font-medium border ${styles}`}>
      {status}
    </span>
  );
};
