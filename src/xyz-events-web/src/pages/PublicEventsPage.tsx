import React, { useState, useEffect } from 'react';
import { Link } from 'react-router-dom';
import { apiClient } from '../services/api';
import { EventItem, PagedResult, EventCategory } from '../types';
import { StatusBadge } from '../components/common/StatusBadge';
import { Search, MapPin, Calendar as CalendarIcon, Users, ArrowRight } from 'lucide-react';

const CATEGORIES: EventCategory[] = [
  'TechnicalConference',
  'InternalTraining',
  'Workshop',
  'Webinar',
  'Hackathon',
  'Cultural',
];

export const PublicEventsPage: React.FC = () => {
  const [events, setEvents] = useState<EventItem[]>([]);
  const [loading, setLoading] = useState(true);
  const [search, setSearch] = useState('');
  const [selectedCategory, setSelectedCategory] = useState<string>('');
  const [page, setPage] = useState(1);
  const [totalPages, setTotalPages] = useState(1);
  const [totalCount, setTotalCount] = useState(0);

  const fetchEvents = async () => {
    setLoading(true);
    try {
      const params = new URLSearchParams({
        status: 'Published',
        pageNumber: page.toString(),
        pageSize: '9',
      });
      if (search) params.append('search', search);
      if (selectedCategory) params.append('category', selectedCategory);

      const res = await apiClient.get<PagedResult<EventItem>>(`/events?${params.toString()}`);
      setEvents(res.data.items);
      setTotalPages(res.data.totalPages);
      setTotalCount(res.data.totalCount);
    } catch {
      setEvents([]);
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    fetchEvents();
  }, [page, selectedCategory]);

  const handleSearchSubmit = (e: React.FormEvent) => {
    e.preventDefault();
    setPage(1);
    fetchEvents();
  };

  return (
    <div className="space-y-6">
      <div className="border-b border-slate-200 pb-5">
        <h1 className="text-xl font-bold text-slate-900 tracking-tight">Event Directory</h1>
        <p className="text-xs text-slate-500 mt-1">
          Explore upcoming conferences, workshops, technical training, and cultural events.
        </p>
      </div>

      {/* Filter and Search Bar */}
      <div className="flex flex-col md:flex-row items-stretch md:items-center justify-between gap-3 bg-white p-3 rounded-md border border-slate-200">
        <form onSubmit={handleSearchSubmit} className="relative flex-1">
          <Search className="w-4 h-4 absolute left-3 top-2.5 text-slate-400" />
          <input
            type="text"
            value={search}
            onChange={(e) => setSearch(e.target.value)}
            placeholder="Search by event title or description..."
            className="w-full text-xs pl-9 pr-4 py-2 border border-slate-200 rounded-md focus:outline-none focus:ring-1 focus:ring-brand-700 bg-slate-50/50"
          />
        </form>

        <div className="flex items-center gap-2">
          <select
            value={selectedCategory}
            onChange={(e) => {
              setSelectedCategory(e.target.value);
              setPage(1);
            }}
            className="text-xs border border-slate-200 rounded-md py-2 px-3 focus:outline-none focus:ring-1 focus:ring-brand-700 bg-white text-slate-700"
          >
            <option value="">All Categories</option>
            {CATEGORIES.map((c) => (
              <option key={c} value={c}>
                {c.replace(/([A-Z])/g, ' $1').trim()}
              </option>
            ))}
          </select>
          <button
            type="button"
            onClick={() => {
              setSearch('');
              setSelectedCategory('');
              setPage(1);
            }}
            className="text-xs text-slate-500 hover:text-slate-800 px-2 py-2 border border-slate-200 rounded-md hover:bg-slate-50"
          >
            Reset
          </button>
        </div>
      </div>

      {/* Results Header */}
      <div className="flex items-center justify-between text-xs text-slate-500">
        <span>Showing {events.length} of {totalCount} published events</span>
      </div>

      {/* Events Grid */}
      {loading ? (
        <div className="p-12 text-center text-xs text-slate-500 bg-white rounded-md border border-slate-200">
          Loading events directory...
        </div>
      ) : events.length === 0 ? (
        <div className="p-12 text-center text-xs text-slate-500 bg-white rounded-md border border-slate-200">
          No published events match your filter criteria.
        </div>
      ) : (
        <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-4">
          {events.map((ev) => (
            <div
              key={ev.id}
              className="bg-white rounded-md border border-slate-200 p-5 flex flex-col justify-between hover:border-slate-300 transition-colors shadow-sm"
            >
              <div>
                <div className="flex items-center justify-between gap-2 mb-2">
                  <span className="text-[11px] font-semibold text-brand-700 uppercase tracking-wider">
                    {ev.category.replace(/([A-Z])/g, ' $1').trim()}
                  </span>
                  <StatusBadge status={ev.status} />
                </div>
                <h3 className="text-sm font-semibold text-slate-900 leading-snug line-clamp-1">
                  {ev.title}
                </h3>
                <p className="text-xs text-slate-600 mt-2 line-clamp-2 leading-relaxed">
                  {ev.description}
                </p>
              </div>

              <div className="mt-5 pt-4 border-t border-slate-100 space-y-2">
                <div className="flex items-center text-xs text-slate-500 gap-2">
                  <CalendarIcon className="w-3.5 h-3.5 text-slate-400 shrink-0" />
                  <span className="tabular-nums">
                    {new Date(ev.startDateUtc).toLocaleDateString(undefined, {
                      month: 'short',
                      day: 'numeric',
                      year: 'numeric',
                    })}
                  </span>
                </div>
                <div className="flex items-center text-xs text-slate-500 gap-2">
                  <MapPin className="w-3.5 h-3.5 text-slate-400 shrink-0" />
                  <span className="truncate">{ev.locationOrMeetingLink}</span>
                </div>
                <div className="flex items-center justify-between text-xs pt-1">
                  <div className="flex items-center gap-1.5 text-slate-600">
                    <Users className="w-3.5 h-3.5 text-slate-400" />
                    <span className="tabular-nums font-medium text-slate-800">
                      {ev.availableSeats}
                    </span>
                    <span className="text-slate-400">/ {ev.capacity} seats left</span>
                  </div>
                  {ev.availableSeats === 0 && (
                    <span className="text-[11px] font-medium text-amber-700">
                      Waitlist Active
                    </span>
                  )}
                </div>

                <div className="pt-2">
                  <Link
                    to={`/events/${ev.id}`}
                    className="w-full inline-flex items-center justify-center gap-1.5 px-3 py-1.5 text-xs font-medium text-white bg-brand-700 hover:bg-brand-800 rounded-md transition-colors"
                  >
                    <span>View Details</span>
                    <ArrowRight className="w-3.5 h-3.5" />
                  </Link>
                </div>
              </div>
            </div>
          ))}
        </div>
      )}

      {/* Pagination */}
      {totalPages > 1 && (
        <div className="flex items-center justify-center gap-2 pt-4">
          <button
            onClick={() => setPage((p) => Math.max(1, p - 1))}
            disabled={page === 1}
            className="text-xs px-3 py-1.5 border border-slate-200 rounded-md disabled:opacity-50 bg-white"
          >
            Previous
          </button>
          <span className="text-xs text-slate-600 tabular-nums px-2">
            Page {page} of {totalPages}
          </span>
          <button
            onClick={() => setPage((p) => Math.min(totalPages, p + 1))}
            disabled={page === totalPages}
            className="text-xs px-3 py-1.5 border border-slate-200 rounded-md disabled:opacity-50 bg-white"
          >
            Next
          </button>
        </div>
      )}
    </div>
  );
};
