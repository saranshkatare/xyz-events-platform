import React, { useState, useEffect } from 'react';
import { useParams, Link } from 'react-router-dom';
import { apiClient } from '../../services/api';
import { EventItem, BookingItem } from '../../types';
import { StatusBadge } from '../../components/common/StatusBadge';
import { Button } from '../../components/common/Button';
import { ArrowLeft, Download, Check, Clock } from 'lucide-react';

export const EventRosterPage: React.FC = () => {
  const { id } = useParams<{ id: string }>();

  const [event, setEvent] = useState<EventItem | null>(null);
  const [bookings, setBookings] = useState<BookingItem[]>([]);
  const [loading, setLoading] = useState(true);
  const [newCapacity, setNewCapacity] = useState<number>(0);
  const [updatingCapacity, setUpdatingCapacity] = useState(false);
  const [markingAttendanceId, setMarkingAttendanceId] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [success, setSuccess] = useState<string | null>(null);

  const fetchRosterData = async () => {
    if (!id) return;
    setLoading(true);
    try {
      const [eventRes, bookingsRes] = await Promise.all([
        apiClient.get<EventItem>(`/events/${id}`),
        apiClient.get<BookingItem[]>(`/events/${id}/bookings`),
      ]);
      setEvent(eventRes.data);
      setNewCapacity(eventRes.data.capacity);
      setBookings(bookingsRes.data);
    } catch {
      setError('Failed to load event roster data.');
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    fetchRosterData();
  }, [id]);

  const handleUpdateCapacity = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!id || !event) return;
    setUpdatingCapacity(true);
    setError(null);
    setSuccess(null);

    try {
      const payload = {
        title: event.title,
        description: event.description,
        category: event.category,
        locationOrMeetingLink: event.locationOrMeetingLink,
        startDateUtc: event.startDateUtc,
        endDateUtc: event.endDateUtc,
        capacity: Number(newCapacity),
      };

      const res = await apiClient.put<EventItem>(`/events/${id}`, payload);
      setEvent(res.data);
      setSuccess('Event capacity updated successfully.');
    } catch (err: unknown) {
      const apiErr = err as { response?: { data?: { detail?: string } } };
      setError(apiErr.response?.data?.detail || 'Failed to update capacity.');
    } finally {
      setUpdatingCapacity(false);
    }
  };

  const handleToggleAttendance = async (bookingId: string, currentStatus: string) => {
    setMarkingAttendanceId(bookingId);
    setError(null);
    try {
      const nextStatus = currentStatus === 'Attended' ? 'Confirmed' : 'Attended';
      await apiClient.patch(`/bookings/${bookingId}/attendance`, { status: nextStatus });
      setBookings((prev) =>
        prev.map((b) => (b.id === bookingId ? { ...b, status: nextStatus as BookingItem['status'] } : b))
      );
    } catch (err: unknown) {
      const apiErr = err as { response?: { data?: { detail?: string } } };
      setError(apiErr.response?.data?.detail || 'Failed to update attendance status.');
    } finally {
      setMarkingAttendanceId(null);
    }
  };

  const handleExportCsv = async () => {
    if (!id) return;
    try {
      const res = await apiClient.get(`/reports/events/${id}/attendance-csv`, {
        responseType: 'blob',
      });
      const url = window.URL.createObjectURL(new Blob([res.data]));
      const link = document.createElement('a');
      link.href = url;
      link.setAttribute('download', `event-attendance-${id}.csv`);
      document.body.appendChild(link);
      link.click();
      link.remove();
    } catch {
      setError('Failed to export CSV report.');
    }
  };

  if (loading) {
    return (
      <div className="p-12 text-center text-xs text-slate-500 bg-white rounded-md border border-slate-200">
        Loading event roster and attendance records...
      </div>
    );
  }

  if (!event) {
    return (
      <div className="p-8 text-center bg-white rounded-md border border-slate-200 space-y-3">
        <p className="text-xs text-slate-600">Event not found.</p>
        <Link to="/organiser/events" className="text-xs font-semibold text-brand-700">
          Back to events list
        </Link>
      </div>
    );
  }

  const confirmedCount = bookings.filter(
    (b) => b.status === 'Confirmed' || b.status === 'Attended'
  ).length;
  const waitlistedCount = bookings.filter((b) => b.status === 'Waitlisted').length;
  const attendedCount = bookings.filter((b) => b.status === 'Attended').length;

  return (
    <div className="space-y-6">
      <Link
        to="/organiser/events"
        className="inline-flex items-center gap-1.5 text-xs text-slate-500 hover:text-slate-800"
      >
        <ArrowLeft className="w-3.5 h-3.5" />
        <span>Back to events list</span>
      </Link>

      {/* Header and Quick Stats */}
      <div className="bg-white rounded-md border border-slate-200 p-6 shadow-sm space-y-4">
        <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4 pb-4 border-b border-slate-100">
          <div>
            <div className="flex items-center gap-2 mb-1">
              <span className="text-xs font-semibold text-brand-700 uppercase tracking-wider">
                {event.category.replace(/([A-Z])/g, ' $1').trim()}
              </span>
              <StatusBadge status={event.status} />
            </div>
            <h1 className="text-xl font-bold text-slate-900 tracking-tight">{event.title}</h1>
          </div>
          <Button
            variant="secondary"
            size="sm"
            onClick={handleExportCsv}
            className="flex items-center gap-1.5"
          >
            <Download className="w-4 h-4 text-slate-500" />
            <span>Export Attendance CSV</span>
          </Button>
        </div>

        {error && (
          <div className="p-3 bg-red-50 border border-red-200 rounded-md text-xs text-red-800">
            {error}
          </div>
        )}

        {success && (
          <div className="p-3 bg-emerald-50 border border-emerald-200 rounded-md text-xs text-emerald-800">
            {success}
          </div>
        )}

        {/* Live Capacity Controls */}
        <div className="grid grid-cols-1 md:grid-cols-4 gap-4 p-4 bg-slate-50 rounded-md border border-slate-200 text-xs">
          <div>
            <span className="text-slate-500 block">Total Capacity</span>
            <span className="text-lg font-bold text-slate-900 tabular-nums">
              {event.capacity} seats
            </span>
          </div>

          <div>
            <span className="text-slate-500 block">Confirmed</span>
            <span className="text-lg font-bold text-emerald-700 tabular-nums">
              {confirmedCount} ({attendedCount} attended)
            </span>
          </div>

          <div>
            <span className="text-slate-500 block">Waitlisted Queue</span>
            <span className="text-lg font-bold text-amber-700 tabular-nums">
              {waitlistedCount} participants
            </span>
          </div>

          <div>
            <form onSubmit={handleUpdateCapacity} className="flex items-center gap-2">
              <div className="flex-1">
                <span className="text-slate-500 block mb-0.5">Adjust Capacity</span>
                <input
                  type="number"
                  min={confirmedCount}
                  value={newCapacity}
                  onChange={(e) => setNewCapacity(Number(e.target.value))}
                  className="w-full text-xs px-2 py-1 border border-slate-200 rounded bg-white tabular-nums"
                />
              </div>
              <Button
                type="submit"
                size="sm"
                isLoading={updatingCapacity}
                className="mt-4 px-2.5 py-1 text-xs"
              >
                Set
              </Button>
            </form>
          </div>
        </div>
      </div>

      {/* Participant Roster Table */}
      <div className="bg-white rounded-md border border-slate-200 overflow-hidden shadow-sm">
        <div className="p-4 border-b border-slate-200 flex items-center justify-between bg-slate-50">
          <h2 className="text-xs font-bold text-slate-800 uppercase tracking-wider">
            Participant Roster ({bookings.length} registered)
          </h2>
        </div>

        {bookings.length === 0 ? (
          <div className="p-12 text-center text-xs text-slate-500">
            No participant registrations recorded for this event.
          </div>
        ) : (
          <div className="overflow-x-auto">
            <table className="w-full text-left border-collapse text-xs">
              <thead>
                <tr className="border-b border-slate-200 bg-white text-slate-600 font-semibold">
                  <th className="py-3 px-4">Participant Name</th>
                  <th className="py-3 px-4">Email</th>
                  <th className="py-3 px-4">Status</th>
                  <th className="py-3 px-4">Registration Date</th>
                  <th className="py-3 px-4 text-right">Attendance Marking</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100">
                {bookings.map((b) => (
                  <tr key={b.id} className="hover:bg-slate-50/50 transition-colors">
                    <td className="py-3 px-4 font-semibold text-slate-900">
                      {b.participantName}
                    </td>
                    <td className="py-3 px-4 text-slate-600">{b.participantEmail}</td>
                    <td className="py-3 px-4">
                      <div className="flex items-center gap-1.5">
                        <StatusBadge status={b.status} />
                        {b.status === 'Waitlisted' && b.waitlistPosition && (
                          <span className="text-[11px] text-amber-700 font-medium tabular-nums flex items-center gap-0.5">
                            <Clock className="w-3 h-3" />
                            <span>#{b.waitlistPosition}</span>
                          </span>
                        )}
                      </div>
                    </td>
                    <td className="py-3 px-4 text-slate-600 tabular-nums">
                      {new Date(b.bookedAtUtc).toLocaleString()}
                    </td>
                    <td className="py-3 px-4 text-right">
                      {b.status === 'Confirmed' && (
                        <button
                          onClick={() => handleToggleAttendance(b.id, b.status)}
                          disabled={markingAttendanceId === b.id}
                          className="inline-flex items-center gap-1 text-xs px-2.5 py-1 border border-emerald-300 bg-emerald-50 text-emerald-800 rounded hover:bg-emerald-100 font-medium"
                        >
                          <Check className="w-3 h-3" />
                          <span>Mark Attended</span>
                        </button>
                      )}
                      {b.status === 'Attended' && (
                        <button
                          onClick={() => handleToggleAttendance(b.id, b.status)}
                          disabled={markingAttendanceId === b.id}
                          className="inline-flex items-center gap-1 text-xs px-2.5 py-1 border border-slate-200 bg-slate-50 text-slate-600 rounded hover:bg-slate-100 font-medium"
                        >
                          <span>Revert to Confirmed</span>
                        </button>
                      )}
                      {b.status === 'Waitlisted' && (
                        <span className="text-[11px] text-slate-400">On Waitlist</span>
                      )}
                      {b.status === 'Cancelled' && (
                        <span className="text-[11px] text-red-500">Cancelled</span>
                      )}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </div>
    </div>
  );
};
