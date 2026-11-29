export type UserRole = 'SuperAdmin' | 'EventOrganiser' | 'Participant';

export type EventCategory =
  | 'TechnicalConference'
  | 'InternalTraining'
  | 'Workshop'
  | 'Webinar'
  | 'Hackathon'
  | 'Cultural';

export type EventStatus = 'Draft' | 'Published' | 'Cancelled' | 'Completed';

export type BookingStatus = 'Confirmed' | 'Waitlisted' | 'Cancelled' | 'Attended';

export type NotificationType =
  | 'BookingConfirmation'
  | 'WaitlistPromotion'
  | 'EventReminder'
  | 'CancellationAlert';

export interface UserProfile {
  id: string;
  email: string;
  fullName: string;
  role: UserRole;
  isActive: boolean;
  createdAtUtc: string;
}

export interface AuthResponse {
  token: string;
  refreshToken: string;
  expiresAtUtc: string;
  userId: string;
  email: string;
  fullName: string;
  role: UserRole;
}

export interface EventItem {
  id: string;
  title: string;
  description: string;
  category: EventCategory;
  locationOrMeetingLink: string;
  startDateUtc: string;
  endDateUtc: string;
  capacity: number;
  confirmedBookingsCount: number;
  waitlistedBookingsCount: number;
  availableSeats: number;
  status: EventStatus;
  organiserId: string;
  organiserName?: string;
  createdAtUtc: string;
  updatedAtUtc?: string;
}

export interface PagedResult<T> {
  items: T[];
  totalCount: number;
  pageNumber: number;
  pageSize: number;
  totalPages: number;
  hasNextPage: boolean;
  hasPreviousPage: boolean;
}

export interface BookingItem {
  id: string;
  eventId: string;
  eventTitle: string;
  eventStartDateUtc: string;
  eventEndDateUtc: string;
  eventLocation: string;
  userId: string;
  participantName: string;
  participantEmail: string;
  status: BookingStatus;
  waitlistPosition: number | null;
  bookedAtUtc: string;
  cancelledAtUtc: string | null;
}

export interface NotificationItem {
  id: string;
  userId: string;
  type: NotificationType;
  message: string;
  isRead: boolean;
  createdAtUtc: string;
}

export interface CategoryBreakdown {
  category: string;
  count: number;
}

export interface StatusBreakdown {
  status: string;
  count: number;
}

export interface DashboardStats {
  totalEvents: number;
  totalConfirmedBookings: number;
  totalWaitlistedBookings: number;
  totalCancelledBookings: number;
  totalAttendedBookings: number;
  overallFillRatePercentage: number;
  overallAttendanceRatePercentage: number;
  eventsByCategory: CategoryBreakdown[];
  eventsByStatus: StatusBreakdown[];
}

export interface ParticipantAttendanceItem {
  bookingId: string;
  userId: string;
  participantName: string;
  participantEmail: string;
  bookingStatus: string;
  waitlistPosition: number | null;
  bookedAtUtc: string;
  cancelledAtUtc: string | null;
}

export interface EventAttendanceReport {
  eventId: string;
  eventTitle: string;
  capacity: number;
  confirmedCount: number;
  waitlistedCount: number;
  cancelledCount: number;
  attendedCount: number;
  fillRatePercentage: number;
  attendanceRatePercentage: number;
  participants: ParticipantAttendanceItem[];
}

export interface ApplicationSettingItem {
  id: string;
  key: string;
  value: string;
  description: string;
  updatedAtUtc: string;
}
