import React, { useState, useEffect } from 'react';
import { Link } from 'react-router-dom';
import { useAuth } from '../../context/AuthContext';
import { apiClient } from '../../services/api';
import { EventItem, PagedResult } from '../../types';
import { StatusBadge } from '../../components/common/StatusBadge';
import { Button } from '../../components/common/Button';
import { Modal } from '../../components/common/Modal';
import { Calendar, Users, Edit3, Send, AlertTriangle, CalendarPlus, XCircle } from 'lucide-react';

export const EventManagementPage: React.FC = () => {
  const { user } = useAuth();
  const [events, setEvents] = useState<EventItem[]>([]);
  const [loading, setLoading] = useState(true);
  const [selectedEvent, setSelectedEvent] = useState<EventItem | null>(null);
  const [actionLoading, setActionLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const fetchOrganisedEvents = async () => {
    if (!user) return;
    setLoading(true);
    try {
      const res = await apiClient.get<PagedResult<EventItem>>('/events', {
        params: {
          organiserId: user.id,
          pageNumber: 1,
          pageSize: 50,
        },
      });
      setEvents(res.data.items);
    } catch {
      setEvents([]);
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    fetchOrganisedEvents();
  }, [user]);

  const handlePublish = async (eventId: string) => {
    setActionLoading(true);
    setError(null);
    try {
      await apiClient.post(`/events/${eventId}/publish`);
      await fetchOrganisedEvents();
    } catch (err: unknown) {
      const apiErr = err as { response?: { data?: { detail?: string } } };
      setError(apiErr.response?.data?.detail || 'Failed to publish event.');
    } finally {
      setActionLoading(false);
    }
  };

  const handleCancelConfirm = async () => {
    if (!selectedEvent) return;
    setActionLoading(true);
    setError(null);
    try {
      await apiClient.post(`/events/${selectedEvent.id}/cancel`);
      setSelectedEvent(null);
      await fetchOrganisedEvents();
    } catch (err: unknown) {
      const apiErr = err as { response?: { data?: { detail?: string } } };
      setError(apiErr.response?.data?.detail || 'Failed to cancel event.');
    } finally {
      setActionLoading(false);
    }
  };

  return (
    <div className="space-y-6">
      <div className="border-b border-slate-200 pb-5 flex items-center justify-between">
        <div>
          <h1 className="text-xl font-bold text-slate-900 tracking-tight">Event Management</h1>
          <p className="text-xs text-slate-500 mt-1">
            Create, publish, update capacity, and supervise participant rosters.
          </p>
        </div>
        <Link
          to="/organiser/events/new"
          className="inline-flex items-center gap-1.5 text-xs font-medium text-white bg-brand-700 hover:bg-brand-800 px-3.5 py-2 rounded-md transition-colors shadow-sm"
        >
          <CalendarPlus className="w-4 h-4" />
          <span>Create New Event</span>
        </Link>
      </div>

      {error && (
        <div className="p-3 bg-red-50 border border-red-200 rounded-md text-xs text-red-800">
          {error}
        </div>
      )}

      {loading ? (
        <div className="p-12 text-center text-xs text-slate-500 bg-white rounded-md border border-slate-200">
          Loading your organised events...
        </div>
      ) : events.length === 0 ? (
        <div className="p-12 text-center bg-white rounded-md border border-slate-200 space-y-3">
          <Calendar className="w-8 h-8 text-slate-300 mx-auto" />
          <p className="text-xs text-slate-600">You haven't created any events yet.</p>
          <Link
            to="/organiser/events/new"
            className="inline-block text-xs font-semibold text-brand-700 hover:text-brand-900"
          >
            Create your first session
          </Link>
        </div>
      ) : (
        <div className="bg-white rounded-md border border-slate-200 overflow-hidden shadow-sm">
          <div className="overflow-x-auto">
            <table className="w-full text-left border-collapse text-xs">
              <thead>
                <tr className="border-b border-slate-200 bg-slate-50 text-slate-600 font-semibold">
                  <th className="py-3 px-4">Event Title</th>
                  <th className="py-3 px-4">Category</th>
                  <th className="py-3 px-4">Schedule</th>
                  <th className="py-3 px-4">Capacity & Fill</th>
                  <th className="py-3 px-4">Status</th>
                  <th className="py-3 px-4 text-right">Actions</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100">
                {events.map((ev) => (
                  <tr key={ev.id} className="hover:bg-slate-50/50 transition-colors">
                    <td className="py-3 px-4 font-semibold text-slate-900">
                      <Link
                        to={`/organiser/events/${ev.id}/roster`}
                        className="hover:text-brand-700 hover:underline"
                      >
                        {ev.title}
                      </Link>
                      <span className="text-[10px] text-slate-400 block truncate max-w-xs mt-0.5">
                        {ev.locationOrMeetingLink}
                      </span>
                    </td>
                    <td className="py-3 px-4 text-slate-600">
                      {ev.category.replace(/([A-Z])/g, ' $1').trim()}
                    </td>
                    <td className="py-3 px-4 text-slate-600 tabular-nums">
                      {new Date(ev.startDateUtc).toLocaleDateString()}
                    </td>
                    <td className="py-3 px-4 tabular-nums">
                      <div className="flex items-center gap-1.5 font-medium text-slate-800">
                        <span>
                          {ev.confirmedBookingsCount} / {ev.capacity} confirmed
                        </span>
                      </div>
                      {ev.waitlistedBookingsCount > 0 && (
                        <span className="text-[11px] text-amber-700 block">
                          {ev.waitlistedBookingsCount} on waitlist
                        </span>
                      )}
                    </td>
                    <td className="py-3 px-4">
                      <StatusBadge status={ev.status} />
                    </td>
                    <td className="py-3 px-4 text-right space-x-2">
                      <Link
                        to={`/organiser/events/${ev.id}/roster`}
                        className="text-brand-700 hover:text-brand-900 font-medium inline-flex items-center gap-1"
                        title="View Roster & Attendance"
                      >
                        <Users className="w-3.5 h-3.5" />
                        <span>Roster</span>
                      </Link>

                      {ev.status === 'Draft' && (
                        <>
                          <Link
                            to={`/organiser/events/${ev.id}/edit`}
                            className="text-slate-600 hover:text-slate-900 font-medium inline-flex items-center gap-1"
                            title="Edit Event"
                          >
                            <Edit3 className="w-3.5 h-3.5" />
                            <span>Edit</span>
                          </Link>
                          <button
                            onClick={() => handlePublish(ev.id)}
                            disabled={actionLoading}
                            className="text-emerald-700 hover:text-emerald-900 font-medium inline-flex items-center gap-1"
                            title="Publish Event"
                          >
                            <Send className="w-3.5 h-3.5" />
                            <span>Publish</span>
                          </button>
                        </>
                      )}

                      {ev.status === 'Published' && (
                        <>
                          <Link
                            to={`/organiser/events/${ev.id}/edit`}
                            className="text-slate-600 hover:text-slate-900 font-medium inline-flex items-center gap-1"
                            title="Edit Event"
                          >
                            <Edit3 className="w-3.5 h-3.5" />
                            <span>Edit</span>
                          </Link>
                          <button
                            onClick={() => setSelectedEvent(ev)}
                            className="text-red-700 hover:text-red-900 font-medium inline-flex items-center gap-1"
                            title="Cancel Event"
                          >
                            <XCircle className="w-3.5 h-3.5" />
                            <span>Cancel</span>
                          </button>
                        </>
                      )}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </div>
      )}

      {/* Cancel Event Modal */}
      <Modal
        isOpen={!!selectedEvent}
        onClose={() => setSelectedEvent(null)}
        title="Cancel Scheduled Event"
      >
        <div className="space-y-4">
          <div className="flex items-start gap-3 p-3 bg-red-50 border border-red-200 rounded-md text-xs text-red-900">
            <AlertTriangle className="w-5 h-5 text-red-700 shrink-0 mt-0.5" />
            <div>
              <p className="font-semibold">Confirm event cancellation</p>
              <p className="mt-1">
                Event: <span className="font-medium">{selectedEvent?.title}</span>
              </p>
              <p className="mt-1 text-slate-600">
                Cancelling this session will transition its status to Cancelled, cancel all confirmed and waitlisted bookings, and dispatch cancellation alerts to all registered participants.
              </p>
            </div>
          </div>

          <div className="flex items-center justify-end gap-2 pt-2">
            <Button
              variant="secondary"
              size="sm"
              onClick={() => setSelectedEvent(null)}
              disabled={actionLoading}
            >
              Back
            </Button>
            <Button
              variant="danger"
              size="sm"
              onClick={handleCancelConfirm}
              isLoading={actionLoading}
            >
              Confirm Cancel Event
            </Button>
          </div>
        </div>
      </Modal>
    </div>
  );
};
