import React, { useState, useEffect } from 'react';
import { Link } from 'react-router-dom';
import { apiClient } from '../../services/api';
import { BookingItem } from '../../types';
import { StatusBadge } from '../../components/common/StatusBadge';
import { Button } from '../../components/common/Button';
import { Modal } from '../../components/common/Modal';
import { Ticket, Calendar, MapPin, AlertTriangle, ExternalLink } from 'lucide-react';

export const MyBookingsPage: React.FC = () => {
  const [bookings, setBookings] = useState<BookingItem[]>([]);
  const [loading, setLoading] = useState(true);
  const [selectedBooking, setSelectedBooking] = useState<BookingItem | null>(null);
  const [cancelling, setCancelling] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const fetchBookings = async () => {
    setLoading(true);
    try {
      const res = await apiClient.get<BookingItem[]>('/bookings/my-history');
      setBookings(res.data);
    } catch {
      setBookings([]);
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    fetchBookings();
  }, []);

  const handleCancelConfirm = async () => {
    if (!selectedBooking) return;
    setCancelling(true);
    setError(null);
    try {
      await apiClient.delete(`/bookings/${selectedBooking.id}`);
      setSelectedBooking(null);
      await fetchBookings();
    } catch (err: unknown) {
      const apiErr = err as { response?: { data?: { detail?: string } } };
      setError(apiErr.response?.data?.detail || 'Failed to cancel registration.');
    } finally {
      setCancelling(false);
    }
  };

  return (
    <div className="space-y-6">
      <div className="border-b border-slate-200 pb-5 flex items-center justify-between">
        <div>
          <h1 className="text-xl font-bold text-slate-900 tracking-tight">My Event Registrations</h1>
          <p className="text-xs text-slate-500 mt-1">
            Review your confirmed registrations, waitlist standings, and past attendance.
          </p>
        </div>
        <Link
          to="/"
          className="text-xs font-medium text-brand-700 hover:text-brand-900 bg-brand-50 border border-brand-200 px-3 py-1.5 rounded-md"
        >
          Browse More Events
        </Link>
      </div>

      {loading ? (
        <div className="p-12 text-center text-xs text-slate-500 bg-white rounded-md border border-slate-200">
          Loading registration history...
        </div>
      ) : bookings.length === 0 ? (
        <div className="p-12 text-center bg-white rounded-md border border-slate-200 space-y-3">
          <Ticket className="w-8 h-8 text-slate-300 mx-auto" />
          <p className="text-xs text-slate-600">You have not registered for any events yet.</p>
          <Link
            to="/"
            className="inline-block text-xs font-semibold text-brand-700 hover:text-brand-900"
          >
            Explore upcoming events
          </Link>
        </div>
      ) : (
        <div className="bg-white rounded-md border border-slate-200 overflow-hidden shadow-sm">
          <div className="overflow-x-auto">
            <table className="w-full text-left border-collapse text-xs">
              <thead>
                <tr className="border-b border-slate-200 bg-slate-50 text-slate-600 font-semibold">
                  <th className="py-3 px-4">Event Details</th>
                  <th className="py-3 px-4">Schedule</th>
                  <th className="py-3 px-4">Location</th>
                  <th className="py-3 px-4">Status / Waitlist</th>
                  <th className="py-3 px-4 text-right">Actions</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100">
                {bookings.map((b) => (
                  <tr key={b.id} className="hover:bg-slate-50/50 transition-colors">
                    <td className="py-3 px-4 font-medium text-slate-900">
                      <Link
                        to={`/events/${b.eventId}`}
                        className="hover:text-brand-700 flex items-center gap-1.5"
                      >
                        <span>{b.eventTitle}</span>
                        <ExternalLink className="w-3 h-3 text-slate-400" />
                      </Link>
                      <span className="text-[10px] text-slate-400 block tabular-nums mt-0.5">
                        Booked: {new Date(b.bookedAtUtc).toLocaleDateString()}
                      </span>
                    </td>
                    <td className="py-3 px-4 text-slate-600 tabular-nums">
                      <div className="flex items-center gap-1.5">
                        <Calendar className="w-3.5 h-3.5 text-slate-400" />
                        <span>{new Date(b.eventStartDateUtc).toLocaleString()}</span>
                      </div>
                    </td>
                    <td className="py-3 px-4 text-slate-600">
                      <div className="flex items-center gap-1.5 truncate max-w-xs">
                        <MapPin className="w-3.5 h-3.5 text-slate-400 shrink-0" />
                        <span className="truncate">{b.eventLocation}</span>
                      </div>
                    </td>
                    <td className="py-3 px-4">
                      <div className="flex items-center gap-2">
                        <StatusBadge status={b.status} />
                        {b.status === 'Waitlisted' && b.waitlistPosition && (
                          <span className="text-[11px] text-amber-700 font-medium tabular-nums">
                            Position #{b.waitlistPosition}
                          </span>
                        )}
                      </div>
                    </td>
                    <td className="py-3 px-4 text-right">
                      {(b.status === 'Confirmed' || b.status === 'Waitlisted') && (
                        <button
                          onClick={() => setSelectedBooking(b)}
                          className="text-red-700 hover:text-red-900 font-medium hover:underline text-xs"
                        >
                          Cancel
                        </button>
                      )}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </div>
      )}

      {/* Cancel Confirmation Modal */}
      <Modal
        isOpen={!!selectedBooking}
        onClose={() => setSelectedBooking(null)}
        title="Cancel Event Registration"
      >
        <div className="space-y-4">
          {error && (
            <div className="p-3 bg-red-50 border border-red-200 rounded-md text-xs text-red-800">
              {error}
            </div>
          )}

          <div className="flex items-start gap-3 p-3 bg-amber-50 border border-amber-200 rounded-md text-xs text-amber-900">
            <AlertTriangle className="w-5 h-5 text-amber-700 shrink-0 mt-0.5" />
            <div>
              <p className="font-semibold">Are you sure you want to cancel your seat?</p>
              <p className="mt-1">
                Event: <span className="font-medium">{selectedBooking?.eventTitle}</span>
              </p>
              {selectedBooking?.status === 'Confirmed' && (
                <p className="mt-1 text-slate-600">
                  Your confirmed seat will be automatically promoted to the next waitlisted participant in FIFO order.
                </p>
              )}
            </div>
          </div>

          <div className="flex items-center justify-end gap-2 pt-2">
            <Button
              variant="secondary"
              size="sm"
              onClick={() => setSelectedBooking(null)}
              disabled={cancelling}
            >
              Keep Seat
            </Button>
            <Button
              variant="danger"
              size="sm"
              onClick={handleCancelConfirm}
              isLoading={cancelling}
            >
              Confirm Cancellation
            </Button>
          </div>
        </div>
      </Modal>
    </div>
  );
};
