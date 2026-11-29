import React, { useState, useEffect } from 'react';
import { apiClient } from '../../services/api';
import { DashboardStats } from '../../types';
import { Calendar, Users, Clock, XCircle, CheckCircle2, TrendingUp, ShieldCheck } from 'lucide-react';

export const AdminDashboardPage: React.FC = () => {
  const [stats, setStats] = useState<DashboardStats | null>(null);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    const fetchStats = async () => {
      setLoading(true);
      try {
        const res = await apiClient.get<DashboardStats>('/reports/dashboard');
        setStats(res.data);
      } catch {
        setStats(null);
      } finally {
        setLoading(false);
      }
    };

    fetchStats();
  }, []);

  if (loading) {
    return (
      <div className="p-12 text-center text-xs text-slate-500 bg-white rounded-md border border-slate-200">
        Aggregating system-wide metrics from database...
      </div>
    );
  }

  if (!stats) {
    return (
      <div className="p-8 text-center text-xs text-slate-500 bg-white rounded-md border border-slate-200">
        Failed to load system dashboard analytics.
      </div>
    );
  }

  return (
    <div className="space-y-6">
      <div className="border-b border-slate-200 pb-5 flex items-center justify-between">
        <div>
          <div className="flex items-center gap-2 mb-1">
            <ShieldCheck className="w-4 h-4 text-brand-700" />
            <span className="text-xs font-semibold text-brand-700 uppercase tracking-wider">
              System Administration
            </span>
          </div>
          <h1 className="text-xl font-bold text-slate-900 tracking-tight">System Analytics & Cross-Event Reports</h1>
          <p className="text-xs text-slate-500 mt-1">
            Global real-time aggregation across all organisers, participants, and company event programs.
          </p>
        </div>
      </div>

      {/* KPI Cards Grid */}
      <div className="grid grid-cols-2 md:grid-cols-4 gap-4">
        <div className="bg-white p-4 rounded-md border border-slate-200 shadow-sm">
          <div className="flex items-center justify-between text-slate-500 mb-2">
            <span className="text-xs font-medium">Global Sessions</span>
            <Calendar className="w-4 h-4 text-slate-400" />
          </div>
          <span className="text-2xl font-bold text-slate-900 tabular-nums">
            {stats.totalEvents}
          </span>
          <span className="text-[11px] text-slate-400 block mt-1">Total system events</span>
        </div>

        <div className="bg-white p-4 rounded-md border border-slate-200 shadow-sm">
          <div className="flex items-center justify-between text-slate-500 mb-2">
            <span className="text-xs font-medium">Total Confirmed</span>
            <Users className="w-4 h-4 text-emerald-600" />
          </div>
          <span className="text-2xl font-bold text-emerald-700 tabular-nums">
            {stats.totalConfirmedBookings}
          </span>
          <span className="text-[11px] text-slate-400 block mt-1">Confirmed participants</span>
        </div>

        <div className="bg-white p-4 rounded-md border border-slate-200 shadow-sm">
          <div className="flex items-center justify-between text-slate-500 mb-2">
            <span className="text-xs font-medium">Global Waitlist</span>
            <Clock className="w-4 h-4 text-amber-600" />
          </div>
          <span className="text-2xl font-bold text-amber-700 tabular-nums">
            {stats.totalWaitlistedBookings}
          </span>
          <span className="text-[11px] text-slate-400 block mt-1">Awaiting openings</span>
        </div>

        <div className="bg-white p-4 rounded-md border border-slate-200 shadow-sm">
          <div className="flex items-center justify-between text-slate-500 mb-2">
            <span className="text-xs font-medium">Cancellations</span>
            <XCircle className="w-4 h-4 text-red-600" />
          </div>
          <span className="text-2xl font-bold text-red-700 tabular-nums">
            {stats.totalCancelledBookings}
          </span>
          <span className="text-[11px] text-slate-400 block mt-1">Total cancellations</span>
        </div>
      </div>

      {/* Aggregate Rates */}
      <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
        <div className="bg-white p-5 rounded-md border border-slate-200 shadow-sm space-y-2">
          <div className="flex items-center justify-between text-xs text-slate-500">
            <span className="font-semibold text-slate-700">Global Seat Utilization Rate</span>
            <TrendingUp className="w-4 h-4 text-brand-700" />
          </div>
          <div className="flex items-baseline gap-2">
            <span className="text-3xl font-bold text-brand-700 tabular-nums">
              {stats.overallFillRatePercentage}%
            </span>
            <span className="text-xs text-slate-400">across all venues</span>
          </div>
          <div className="w-full bg-slate-100 rounded-full h-2 mt-2">
            <div
              className="bg-brand-700 h-2 rounded-full"
              style={{ width: `${Math.min(100, stats.overallFillRatePercentage)}%` }}
            ></div>
          </div>
        </div>

        <div className="bg-white p-5 rounded-md border border-slate-200 shadow-sm space-y-2">
          <div className="flex items-center justify-between text-xs text-slate-500">
            <span className="font-semibold text-slate-700">Company Attendance Rate</span>
            <CheckCircle2 className="w-4 h-4 text-emerald-700" />
          </div>
          <div className="flex items-baseline gap-2">
            <span className="text-3xl font-bold text-emerald-700 tabular-nums">
              {stats.overallAttendanceRatePercentage}%
            </span>
            <span className="text-xs text-slate-400">turnout rate</span>
          </div>
          <div className="w-full bg-slate-100 rounded-full h-2 mt-2">
            <div
              className="bg-emerald-700 h-2 rounded-full"
              style={{ width: `${Math.min(100, stats.overallAttendanceRatePercentage)}%` }}
            ></div>
          </div>
        </div>
      </div>

      {/* Breakdowns */}
      <div className="grid grid-cols-1 md:grid-cols-2 gap-6">
        <div className="bg-white rounded-md border border-slate-200 p-5 shadow-sm">
          <h2 className="text-xs font-bold text-slate-900 uppercase tracking-wider mb-4">
            Sessions by Program Category
          </h2>
          <div className="divide-y divide-slate-100">
            {stats.eventsByCategory.map((c) => (
              <div key={c.category} className="py-2.5 flex items-center justify-between text-xs">
                <span className="text-slate-700">{c.category.replace(/([A-Z])/g, ' $1').trim()}</span>
                <span className="font-semibold text-slate-900 tabular-nums">{c.count}</span>
              </div>
            ))}
          </div>
        </div>

        <div className="bg-white rounded-md border border-slate-200 p-5 shadow-sm">
          <h2 className="text-xs font-bold text-slate-900 uppercase tracking-wider mb-4">
            Sessions by Status
          </h2>
          <div className="divide-y divide-slate-100">
            {stats.eventsByStatus.map((s) => (
              <div key={s.status} className="py-2.5 flex items-center justify-between text-xs">
                <span className="text-slate-700">{s.status}</span>
                <span className="font-semibold text-slate-900 tabular-nums">{s.count}</span>
              </div>
            ))}
          </div>
        </div>
      </div>
    </div>
  );
};
