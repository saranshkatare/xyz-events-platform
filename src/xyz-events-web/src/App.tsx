import React from 'react';
import { BrowserRouter, Routes, Route, Navigate, useLocation } from 'react-router-dom';
import { AuthProvider, useAuth } from './context/AuthContext';
import { Navbar } from './components/common/Navbar';
import { Sidebar } from './components/common/Sidebar';

import { PublicEventsPage } from './pages/PublicEventsPage';
import { EventDetailPage } from './pages/EventDetailPage';
import { LoginPage } from './pages/LoginPage';
import { RegisterPage } from './pages/RegisterPage';
import { ForgotPasswordPage } from './pages/ForgotPasswordPage';

import { MyBookingsPage } from './pages/ParticipantPortal/MyBookingsPage';
import { ProfilePage } from './pages/ParticipantPortal/ProfilePage';

import { OrganiserDashboardPage } from './pages/OrganiserPortal/OrganiserDashboardPage';
import { EventManagementPage } from './pages/OrganiserPortal/EventManagementPage';
import { CreateEditEventPage } from './pages/OrganiserPortal/CreateEditEventPage';
import { EventRosterPage } from './pages/OrganiserPortal/EventRosterPage';

import { AdminDashboardPage } from './pages/AdminPortal/AdminDashboardPage';
import { UserManagementPage } from './pages/AdminPortal/UserManagementPage';
import { ApplicationSettingsPage } from './pages/AdminPortal/ApplicationSettingsPage';

interface ProtectedRouteProps {
  children: React.ReactNode;
  allowedRoles?: string[];
}

const ProtectedRoute: React.FC<ProtectedRouteProps> = ({ children, allowedRoles }) => {
  const { isAuthenticated, isLoading, role } = useAuth();
  const location = useLocation();

  if (isLoading) {
    return (
      <div className="p-12 text-center text-xs text-slate-500">
        Authenticating session...
      </div>
    );
  }

  if (!isAuthenticated) {
    return <Navigate to={`/login?redirect=${encodeURIComponent(location.pathname)}`} replace />;
  }

  if (allowedRoles && role && !allowedRoles.includes(role)) {
    return (
      <div className="p-8 text-center bg-white rounded-md border border-slate-200 space-y-2">
        <h2 className="text-sm font-bold text-red-700">Access Restricted</h2>
        <p className="text-xs text-slate-500">
          Your current account role ({role}) does not have permission to view this section.
        </p>
      </div>
    );
  }

  return <>{children}</>;
};

const AppLayout: React.FC<{ children: React.ReactNode }> = ({ children }) => {
  return (
    <div className="min-h-screen flex flex-col bg-slate-50 text-slate-900">
      <Navbar />
      <div className="flex flex-1">
        <Sidebar />
        <main className="flex-1 p-6 md:p-8 max-w-7xl mx-auto w-full overflow-x-hidden">
          {children}
        </main>
      </div>
    </div>
  );
};

export const App: React.FC = () => {
  return (
    <AuthProvider>
      <BrowserRouter>
        <AppLayout>
          <Routes>
            {/* Public Entry Routes */}
            <Route path="/" element={<PublicEventsPage />} />
            <Route path="/events" element={<PublicEventsPage />} />
            <Route path="/events/:id" element={<EventDetailPage />} />
            <Route path="/login" element={<LoginPage />} />
            <Route path="/register" element={<RegisterPage />} />
            <Route path="/forgot-password" element={<ForgotPasswordPage />} />

            {/* Participant Routes */}
            <Route
              path="/my-bookings"
              element={
                <ProtectedRoute>
                  <MyBookingsPage />
                </ProtectedRoute>
              }
            />
            <Route
              path="/profile"
              element={
                <ProtectedRoute>
                  <ProfilePage />
                </ProtectedRoute>
              }
            />

            {/* Event Organiser Routes */}
            <Route
              path="/organiser/dashboard"
              element={
                <ProtectedRoute allowedRoles={['EventOrganiser', 'SuperAdmin']}>
                  <OrganiserDashboardPage />
                </ProtectedRoute>
              }
            />
            <Route
              path="/organiser/events"
              element={
                <ProtectedRoute allowedRoles={['EventOrganiser', 'SuperAdmin']}>
                  <EventManagementPage />
                </ProtectedRoute>
              }
            />
            <Route
              path="/organiser/events/new"
              element={
                <ProtectedRoute allowedRoles={['EventOrganiser', 'SuperAdmin']}>
                  <CreateEditEventPage />
                </ProtectedRoute>
              }
            />
            <Route
              path="/organiser/events/:id/edit"
              element={
                <ProtectedRoute allowedRoles={['EventOrganiser', 'SuperAdmin']}>
                  <CreateEditEventPage />
                </ProtectedRoute>
              }
            />
            <Route
              path="/organiser/events/:id/roster"
              element={
                <ProtectedRoute allowedRoles={['EventOrganiser', 'SuperAdmin']}>
                  <EventRosterPage />
                </ProtectedRoute>
              }
            />

            {/* Super Admin Routes */}
            <Route
              path="/admin/dashboard"
              element={
                <ProtectedRoute allowedRoles={['SuperAdmin']}>
                  <AdminDashboardPage />
                </ProtectedRoute>
              }
            />
            <Route
              path="/admin/users"
              element={
                <ProtectedRoute allowedRoles={['SuperAdmin']}>
                  <UserManagementPage />
                </ProtectedRoute>
              }
            />
            <Route
              path="/admin/settings"
              element={
                <ProtectedRoute allowedRoles={['SuperAdmin']}>
                  <ApplicationSettingsPage />
                </ProtectedRoute>
              }
            />

            {/* Fallback */}
            <Route path="*" element={<Navigate to="/" replace />} />
          </Routes>
        </AppLayout>
      </BrowserRouter>
    </AuthProvider>
  );
};
