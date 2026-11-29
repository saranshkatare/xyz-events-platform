import React, { useState, useEffect } from 'react';
import { useNavigate, useParams, Link } from 'react-router-dom';
import { apiClient } from '../../services/api';
import { EventItem, EventCategory } from '../../types';
import { Button } from '../../components/common/Button';
import { ArrowLeft } from 'lucide-react';

const CATEGORIES: EventCategory[] = [
  'TechnicalConference',
  'InternalTraining',
  'Workshop',
  'Webinar',
  'Hackathon',
  'Cultural',
];

export const CreateEditEventPage: React.FC = () => {
  const navigate = useNavigate();
  const { id } = useParams<{ id: string }>();
  const isEditing = !!id;

  const [title, setTitle] = useState('');
  const [description, setDescription] = useState('');
  const [category, setCategory] = useState<EventCategory>('TechnicalConference');
  const [locationOrMeetingLink, setLocationOrMeetingLink] = useState('');
  const [startDateUtc, setStartDateUtc] = useState('');
  const [endDateUtc, setEndDateUtc] = useState('');
  const [capacity, setCapacity] = useState<number>(50);
  const [currentConfirmed, setCurrentConfirmed] = useState<number>(0);

  const [loading, setLoading] = useState(false);
  const [initialLoading, setInitialLoading] = useState(isEditing);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    if (isEditing && id) {
      const fetchEvent = async () => {
        try {
          const res = await apiClient.get<EventItem>(`/events/${id}`);
          const ev = res.data;
          setTitle(ev.title);
          setDescription(ev.description);
          setCategory(ev.category);
          setLocationOrMeetingLink(ev.locationOrMeetingLink);
          setStartDateUtc(ev.startDateUtc.slice(0, 16));
          setEndDateUtc(ev.endDateUtc.slice(0, 16));
          setCapacity(ev.capacity);
          setCurrentConfirmed(ev.confirmedBookingsCount);
        } catch {
          setError('Failed to load event details.');
        } finally {
          setInitialLoading(false);
        }
      };
      fetchEvent();
    }
  }, [id, isEditing]);

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setError(null);
    setLoading(true);

    try {
      const payload = {
        title: title.trim(),
        description: description.trim(),
        category,
        locationOrMeetingLink: locationOrMeetingLink.trim(),
        startDateUtc: new Date(startDateUtc).toISOString(),
        endDateUtc: new Date(endDateUtc).toISOString(),
        capacity: Number(capacity),
      };

      if (isEditing) {
        await apiClient.put(`/events/${id}`, payload);
      } else {
        await apiClient.post('/events', payload);
      }

      navigate('/organiser/events');
    } catch (err: unknown) {
      const apiErr = err as {
        response?: { data?: { detail?: string; errors?: Record<string, string[]> } };
      };
      const detail = apiErr.response?.data?.detail;
      const errors = apiErr.response?.data?.errors;

      if (errors) {
        const first = Object.values(errors).flat()[0];
        setError(first || 'Validation failed.');
      } else {
        setError(detail || 'Failed to save event.');
      }
    } finally {
      setLoading(false);
    }
  };

  if (initialLoading) {
    return (
      <div className="p-12 text-center text-xs text-slate-500 bg-white rounded-md border border-slate-200">
        Loading event configuration...
      </div>
    );
  }

  return (
    <div className="max-w-2xl mx-auto space-y-6">
      <Link
        to="/organiser/events"
        className="inline-flex items-center gap-1.5 text-xs text-slate-500 hover:text-slate-800"
      >
        <ArrowLeft className="w-3.5 h-3.5" />
        <span>Back to events list</span>
      </Link>

      <div className="bg-white rounded-md border border-slate-200 p-6 md:p-8 shadow-sm space-y-6">
        <div className="border-b border-slate-100 pb-4">
          <h1 className="text-lg font-bold text-slate-900 tracking-tight">
            {isEditing ? 'Edit Event Details' : 'Create New Event Session'}
          </h1>
          <p className="text-xs text-slate-500 mt-1">
            Configure schedule, capacity limits, and venue information.
          </p>
        </div>

        {error && (
          <div className="p-3 bg-red-50 border border-red-200 rounded-md text-xs text-red-800">
            {error}
          </div>
        )}

        <form onSubmit={handleSubmit} className="space-y-4">
          <div>
            <label className="block text-xs font-semibold text-slate-700 mb-1">
              Event Title
            </label>
            <input
              type="text"
              required
              value={title}
              onChange={(e) => setTitle(e.target.value)}
              placeholder="e.g. Enterprise Cloud Architecture Workshop"
              className="w-full text-xs px-3 py-2 border border-slate-200 rounded-md focus:outline-none focus:ring-1 focus:ring-brand-700 bg-white"
            />
          </div>

          <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
            <div>
              <label className="block text-xs font-semibold text-slate-700 mb-1">
                Category
              </label>
              <select
                value={category}
                onChange={(e) => setCategory(e.target.value as EventCategory)}
                className="w-full text-xs px-3 py-2 border border-slate-200 rounded-md focus:outline-none focus:ring-1 focus:ring-brand-700 bg-white text-slate-800"
              >
                {CATEGORIES.map((c) => (
                  <option key={c} value={c}>
                    {c.replace(/([A-Z])/g, ' $1').trim()}
                  </option>
                ))}
              </select>
            </div>

            <div>
              <label className="block text-xs font-semibold text-slate-700 mb-1">
                Capacity Limit (Seats)
              </label>
              <input
                type="number"
                min={isEditing ? currentConfirmed : 1}
                required
                value={capacity}
                onChange={(e) => setCapacity(Number(e.target.value))}
                className="w-full text-xs px-3 py-2 border border-slate-200 rounded-md focus:outline-none focus:ring-1 focus:ring-brand-700 bg-white tabular-nums"
              />
              {isEditing && currentConfirmed > 0 && (
                <span className="text-[11px] text-slate-400 block mt-1 tabular-nums">
                  Minimum allowed: {currentConfirmed} (current confirmed bookings)
                </span>
              )}
            </div>
          </div>

          <div>
            <label className="block text-xs font-semibold text-slate-700 mb-1">
              Location or Meeting Link
            </label>
            <input
              type="text"
              required
              value={locationOrMeetingLink}
              onChange={(e) => setLocationOrMeetingLink(e.target.value)}
              placeholder="e.g. Auditorium B, Bengaluru Campus or https://teams.microsoft.com/..."
              className="w-full text-xs px-3 py-2 border border-slate-200 rounded-md focus:outline-none focus:ring-1 focus:ring-brand-700 bg-white"
            />
          </div>

          <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
            <div>
              <label className="block text-xs font-semibold text-slate-700 mb-1">
                Start Date and Time
              </label>
              <input
                type="datetime-local"
                required
                value={startDateUtc}
                onChange={(e) => setStartDateUtc(e.target.value)}
                className="w-full text-xs px-3 py-2 border border-slate-200 rounded-md focus:outline-none focus:ring-1 focus:ring-brand-700 bg-white tabular-nums"
              />
            </div>

            <div>
              <label className="block text-xs font-semibold text-slate-700 mb-1">
                End Date and Time
              </label>
              <input
                type="datetime-local"
                required
                value={endDateUtc}
                onChange={(e) => setEndDateUtc(e.target.value)}
                className="w-full text-xs px-3 py-2 border border-slate-200 rounded-md focus:outline-none focus:ring-1 focus:ring-brand-700 bg-white tabular-nums"
              />
            </div>
          </div>

          <div>
            <label className="block text-xs font-semibold text-slate-700 mb-1">
              Description
            </label>
            <textarea
              required
              rows={4}
              value={description}
              onChange={(e) => setDescription(e.target.value)}
              placeholder="Provide a detailed agenda, prerequisites, and targets for participants..."
              className="w-full text-xs px-3 py-2 border border-slate-200 rounded-md focus:outline-none focus:ring-1 focus:ring-brand-700 bg-white leading-relaxed"
            />
          </div>

          <div className="flex items-center justify-end gap-2 pt-4 border-t border-slate-100">
            <Link
              to="/organiser/events"
              className="text-xs px-3 py-2 border border-slate-200 rounded-md text-slate-600 hover:bg-slate-50"
            >
              Cancel
            </Link>
            <Button type="submit" isLoading={loading} size="sm">
              {isEditing ? 'Save Changes' : 'Create Draft Event'}
            </Button>
          </div>
        </form>
      </div>
    </div>
  );
};
