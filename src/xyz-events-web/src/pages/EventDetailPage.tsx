import React, { useState, useEffect } from 'react';
import { useParams, Link } from 'react-router-dom';
import { apiClient } from '../services/api';
import { useAuth } from '../context/AuthContext';
import { EventItem, BookingItem } from '../types';
import { StatusBadge } from '../components/common/StatusBadge';
import { Button } from '../components/common/Button';
import { Calendar, MapPin, Users, ArrowLeft, CheckCircle2, Clock } from 'lucide-react';

export const EventDetailPage: React.FC = () => {
  const { id } = useParams<{ id: string }>();
  const { isAuthenticated } = useAuth();

  const [event, setEvent] = useState<EventItem | null>(null);
  const [loading, setLoading] = useState(true);
  const [bookingLoading, setBookingLoading] = useState(false);
  const [existingBooking, setExistingBooking] = useState<BookingItem | null>(null);
  const [successMessage, setSuccessMessage] = useState<string | null>(null);
  const [errorMessage, setErrorMessage] = useState<string | null>(null);

  const fetchEventAndUserBooking = async () => {
    if (!id) return;
    setLoading(true);
    try {
      const res = await apiClient.get<EventItem>(`/events/${id}`);
      setEvent(res.data);

      if (isAuthenticated) {
        try {
          const bookingsRes = await apiClient.get<BookingItem[]>('/bookings/my-history');
          const matched = bookingsRes.data.find(
            (b) => b.eventId === id && (b.status === 'Confirmed' || b.status === 'Waitlisted')
          );
          setExistingBooking(matched || null);
        } catch {
          // ignore
        }
      }
    } catch (err: unknown) {
      const error = err as { response?: { data?: { detail?: string } } };
      setErrorMessage(error.response?.data?.detail || 'Failed to load event details.');
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    fetchEventAndUserBooking();
  }, [id, isAuthenticated]);

  const handleBook = async () => {
    if (!id) return;
    setBookingLoading(true);
    setErrorMessage(null);
    setSuccessMessage(null);

    try {
      const res = await apiClient.post<BookingItem>(`/events/${id}/bookings`);
      setExistingBooking(res.data);
      if (res.data.status === 'Confirmed') {
        setSuccessMessage('Your registration has been confirmed.');
      } else {
        setSuccessMessage(
          `You have been added to the waitlist at position ${res.data.waitlistPosition}.`
        );
      }
      // Refresh event capacity data
      const refreshedEvent = await apiClient.get<EventItem>(`/events/${id}`);
      setEvent(refreshedEvent.data);
    } catch (err: unknown) {
      const error = err as { response?: { data?: { detail?: string } } };
      setErrorMessage(error.response?.data?.detail || 'An error occurred while creating booking.');
    } finally {
      setBookingLoading(false);
    }
  };

  if (loading) {
    return (
      <div className="p-12 text-center text-xs text-slate-500 bg-white rounded-md border border-slate-200">
        Loading event information...
      </div>
    );
  }

  if (!event) {
    return (
      <div className="p-8 text-center bg-white rounded-md border border-slate-200 space-y-3">
        <p className="text-sm text-slate-600">Event not found or has been cancelled.</p>
        <Link
          to="/"
          className="inline-flex items-center gap-1.5 text-xs text-brand-700 hover:text-brand-900 font-medium"
        >
          <ArrowLeft className="w-3.5 h-3.5" />
          <span>Back to directory</span>
        </Link>
      </div>
    );
  }

  const isFull = event.availableSeats === 0;

  return (
    <div className="max-w-4xl mx-auto space-y-6">
      <Link
        to="/"
        className="inline-flex items-center gap-1.5 text-xs text-slate-500 hover:text-slate-800 transition-colors"
      >
        <ArrowLeft className="w-3.5 h-3.5" />
        <span>Return to events directory</span>
      </Link>

      {/* Main Event Card */}
      <div className="bg-white rounded-md border border-slate-200 p-6 md:p-8 space-y-6 shadow-sm">
        <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4 pb-6 border-b border-slate-200">
          <div>
            <div className="flex items-center gap-2 mb-2">
              <span className="text-xs font-semibold text-brand-700 uppercase tracking-wider">
                {event.category.replace(/([A-Z])/g, ' $1').trim()}
              </span>
              <StatusBadge status={event.status} />
            </div>
            <h1 className="text-xl md:text-2xl font-bold text-slate-900 tracking-tight">
              {event.title}
            </h1>
          </div>
        </div>

        {/* Status Alerts */}
        {successMessage && (
          <div className="p-4 bg-emerald-50 border border-emerald-200 rounded-md flex items-start gap-3 text-xs text-emerald-800">
            <CheckCircle2 className="w-4 h-4 text-emerald-600 shrink-0 mt-0.5" />
            <div>
              <p className="font-semibold">{successMessage}</p>
              <Link to="/my-bookings" className="underline font-medium mt-1 inline-block">
                View in My Registrations
              </Link>
            </div>
          </div>
        )}

        {errorMessage && (
          <div className="p-4 bg-red-50 border border-red-200 rounded-md text-xs text-red-800">
            {errorMessage}
          </div>
        )}

        {/* Schedule & Venue Meta */}
        <div className="grid grid-cols-1 md:grid-cols-3 gap-4 p-4 bg-slate-50 rounded-md border border-slate-200 text-xs">
          <div className="flex items-start gap-2.5">
            <Calendar className="w-4 h-4 text-slate-500 mt-0.5 shrink-0" />
            <div>
              <span className="font-semibold text-slate-800 block">Date & Time</span>
              <span className="text-slate-600 tabular-nums">
                {new Date(event.startDateUtc).toLocaleString()} UTC
              </span>
              <span className="text-slate-400 block text-[11px] tabular-nums mt-0.5">
                Ends: {new Date(event.endDateUtc).toLocaleString()} UTC
              </span>
            </div>
          </div>

          <div className="flex items-start gap-2.5">
            <MapPin className="w-4 h-4 text-slate-500 mt-0.5 shrink-0" />
            <div>
              <span className="font-semibold text-slate-800 block">Location / Meeting</span>
              <span className="text-slate-600">{event.locationOrMeetingLink}</span>
            </div>
          </div>

          <div className="flex items-start gap-2.5">
            <Users className="w-4 h-4 text-slate-500 mt-0.5 shrink-0" />
            <div>
              <span className="font-semibold text-slate-800 block">Capacity & Availability</span>
              <span className="text-slate-800 font-bold tabular-nums">
                {event.availableSeats} of {event.capacity} seats remaining
              </span>
              {event.waitlistedBookingsCount > 0 && (
                <span className="text-amber-700 block text-[11px] tabular-nums mt-0.5">
                  Waitlist: {event.waitlistedBookingsCount} participants
                </span>
              )}
            </div>
          </div>
        </div>

        {/* Description */}
        <div className="space-y-2">
          <h2 className="text-xs font-bold text-slate-900 uppercase tracking-wider">
            Event Description
          </h2>
          <div className="text-xs md:text-sm text-slate-700 leading-relaxed whitespace-pre-line border-t border-slate-100 pt-3">
            {event.description}
          </div>
        </div>

        {/* Registration CTA Area */}
        <div className="pt-6 border-t border-slate-200">
          {existingBooking ? (
            <div className="p-4 bg-slate-50 border border-slate-200 rounded-md flex items-center justify-between">
              <div className="flex items-center gap-3">
                <Clock className="w-5 h-5 text-brand-700" />
                <div>
                  <p className="text-xs font-semibold text-slate-900">
                    You have an active registration for this event.
                  </p>
                  <p className="text-[11px] text-slate-600 mt-0.5">
                    Status:{' '}
                    <span className="font-semibold">{existingBooking.status}</span>
                    {existingBooking.waitlistPosition && (
                      <span className="tabular-nums">
                        {' '}
                        (Position: {existingBooking.waitlistPosition})
                      </span>
                    )}
                  </p>
                </div>
              </div>
              <Link
                to="/my-bookings"
                className="text-xs font-medium text-brand-700 hover:text-brand-900 px-3 py-1.5 border border-slate-200 bg-white rounded-md"
              >
                Manage Booking
              </Link>
            </div>
          ) : isAuthenticated ? (
            <div className="flex flex-col sm:flex-row items-center justify-between gap-4">
              <div>
                <p className="text-xs font-semibold text-slate-900">
                  {isFull ? 'Event is currently at maximum capacity' : 'Open for participant registration'}
                </p>
                <p className="text-[11px] text-slate-500 mt-0.5">
                  {isFull
                    ? 'Join the waitlist to receive automated promotion if a confirmed participant cancels.'
                    : 'Instant confirmation. Cancellation is supported up to event start.'}
                </p>
              </div>
              <Button
                onClick={handleBook}
                isLoading={bookingLoading}
                variant={isFull ? 'secondary' : 'primary'}
                className="w-full sm:w-auto px-6 py-2.5 text-xs font-semibold"
              >
                {isFull ? 'Join Event Waitlist' : 'Book Confirmed Seat'}
              </Button>
            </div>
          ) : (
            <div className="flex items-center justify-between p-4 bg-slate-50 border border-slate-200 rounded-md">
              <div>
                <p className="text-xs font-semibold text-slate-900">Sign in to register</p>
                <p className="text-[11px] text-slate-500 mt-0.5">
                  Registration requires an active XYZ Events participant account.
                </p>
              </div>
              <Link
                to={`/login?redirect=/events/${event.id}`}
                className="text-xs font-medium text-white bg-brand-700 hover:bg-brand-800 px-4 py-2 rounded-md transition-colors"
              >
                Sign In
              </Link>
            </div>
          )}
        </div>
      </div>
    </div>
  );
};
