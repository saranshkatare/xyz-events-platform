import React, { useState, useEffect } from 'react';
import { Link } from 'react-router-dom';
import { apiClient } from '../../services/api';
import { DashboardStats } from '../../types';
import { Calendar, Users, Clock, XCircle, CheckCircle2, TrendingUp, CalendarPlus } from 'lucide-react';

export const OrganiserDashboardPage: React.FC = () => {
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
        Querying operational metrics from database...
      </div>
    );
  }

  if (!stats) {
    return (
      <div className="p-8 text-center text-xs text-slate-500 bg-white rounded-md border border-slate-200">
        Failed to load dashboard metrics.
      </div>
    );
  }

  return (
    <div className="space-y-6">
      <div className="border-b border-slate-200 pb-5 flex items-center justify-between">
        <div>
          <h1 className="text-xl font-bold text-slate-900 tracking-tight">Organiser Dashboard</h1>
          <p className="text-xs text-slate-500 mt-1">
            Real-time analytics and participant metrics across your organised sessions.
          </p>
        </div>
        <Link
          to="/organiser/events/new"
          className="inline-flex items-center gap-1.5 text-xs font-medium text-white bg-brand-700 hover:bg-brand-800 px-3 py-1.5 rounded-md transition-colors"
        >
          <CalendarPlus className="w-3.5 h-3.5" />
          <span>New Event</span>
        </Link>
      </div>

      {/* KPI Cards Grid */}
      <div className="grid grid-cols-2 md:grid-cols-4 gap-4">
        <div className="bg-white p-4 rounded-md border border-slate-200 shadow-sm">
          <div className="flex items-center justify-between text-slate-500 mb-2">
            <span className="text-xs font-medium">Total Events</span>
            <Calendar className="w-4 h-4 text-slate-400" />
          </div>
          <span className="text-2xl font-bold text-slate-900 tabular-nums">
            {stats.totalEvents}
          </span>
          <span className="text-[11px] text-slate-400 block mt-1">Active & draft sessions</span>
        </div>

        <div className="bg-white p-4 rounded-md border border-slate-200 shadow-sm">
          <div className="flex items-center justify-between text-slate-500 mb-2">
            <span className="text-xs font-medium">Confirmed Bookings</span>
            <Users className="w-4 h-4 text-emerald-600" />
          </div>
          <span className="text-2xl font-bold text-emerald-700 tabular-nums">
            {stats.totalConfirmedBookings}
          </span>
          <span className="text-[11px] text-slate-400 block mt-1">Confirmed participants</span>
        </div>

        <div className="bg-white p-4 rounded-md border border-slate-200 shadow-sm">
          <div className="flex items-center justify-between text-slate-500 mb-2">
            <span className="text-xs font-medium">Waitlisted Queue</span>
            <Clock className="w-4 h-4 text-amber-600" />
          </div>
          <span className="text-2xl font-bold text-amber-700 tabular-nums">
            {stats.totalWaitlistedBookings}
          </span>
          <span className="text-[11px] text-slate-400 block mt-1">Queued for open seats</span>
        </div>

        <div className="bg-white p-4 rounded-md border border-slate-200 shadow-sm">
          <div className="flex items-center justify-between text-slate-500 mb-2">
            <span className="text-xs font-medium">Cancellations</span>
            <XCircle className="w-4 h-4 text-red-600" />
          </div>
          <span className="text-2xl font-bold text-red-700 tabular-nums">
            {stats.totalCancelledBookings}
          </span>
          <span className="text-[11px] text-slate-400 block mt-1">Promotions triggered</span>
        </div>
      </div>

      {/* Aggregate Rates */}
      <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
        <div className="bg-white p-5 rounded-md border border-slate-200 shadow-sm space-y-2">
          <div className="flex items-center justify-between text-xs text-slate-500">
            <span className="font-semibold text-slate-700">Overall Event Fill Rate</span>
            <TrendingUp className="w-4 h-4 text-brand-700" />
          </div>
          <div className="flex items-baseline gap-2">
            <span className="text-3xl font-bold text-brand-700 tabular-nums">
              {stats.overallFillRatePercentage}%
            </span>
            <span className="text-xs text-slate-400">capacity utilization</span>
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
            <span className="font-semibold text-slate-700">Participant Attendance Rate</span>
            <CheckCircle2 className="w-4 h-4 text-emerald-700" />
          </div>
          <div className="flex items-baseline gap-2">
            <span className="text-3xl font-bold text-emerald-700 tabular-nums">
              {stats.overallAttendanceRatePercentage}%
            </span>
            <span className="text-xs text-slate-400">attended / confirmed</span>
          </div>
          <div className="w-full bg-slate-100 rounded-full h-2 mt-2">
            <div
              className="bg-emerald-700 h-2 rounded-full"
              style={{ width: `${Math.min(100, stats.overallAttendanceRatePercentage)}%` }}
            ></div>
          </div>
        </div>
      </div>

      {/* Breakdowns Tables */}
      <div className="grid grid-cols-1 md:grid-cols-2 gap-6">
        <div className="bg-white rounded-md border border-slate-200 p-5 shadow-sm">
          <h2 className="text-xs font-bold text-slate-900 uppercase tracking-wider mb-4">
            Sessions by Category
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
