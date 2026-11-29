import React from 'react';
import { NavLink } from 'react-router-dom';
import { useAuth } from '../../context/AuthContext';
import {
  Calendar,
  Ticket,
  User,
  LayoutDashboard,
  CalendarPlus,
  Users,
  Settings,
  ShieldCheck,
  Briefcase
} from 'lucide-react';

export const Sidebar: React.FC = () => {
  const { isAuthenticated, isSuperAdmin, isOrganiser } = useAuth();

  const navClass = ({ isActive }: { isActive: boolean }) =>
    `flex items-center gap-2.5 px-3 py-2 rounded-md text-xs font-medium transition-colors ${
      isActive
        ? 'bg-brand-50 text-brand-700 border border-brand-200'
        : 'text-slate-600 hover:text-slate-900 hover:bg-slate-100'
    }`;

  return (
    <aside className="w-60 bg-white border-r border-slate-200 min-h-[calc(100vh-3.5rem)] p-4 flex flex-col gap-6">
      <div>
        <span className="text-[10px] font-bold text-slate-400 tracking-wider uppercase px-3 block mb-2">
          Public Directory
        </span>
        <nav className="flex flex-col gap-1">
          <NavLink to="/" end className={navClass}>
            <Calendar className="w-4 h-4 text-slate-500" />
            <span>Browse Events</span>
          </NavLink>
        </nav>
      </div>

      {isAuthenticated && (
        <div>
          <span className="text-[10px] font-bold text-slate-400 tracking-wider uppercase px-3 block mb-2">
            Participant Portal
          </span>
          <nav className="flex flex-col gap-1">
            <NavLink to="/my-bookings" className={navClass}>
              <Ticket className="w-4 h-4 text-slate-500" />
              <span>My Registrations</span>
            </NavLink>
            <NavLink to="/profile" className={navClass}>
              <User className="w-4 h-4 text-slate-500" />
              <span>User Profile</span>
            </NavLink>
          </nav>
        </div>
      )}

      {isAuthenticated && isOrganiser && (
        <div>
          <span className="text-[10px] font-bold text-slate-400 tracking-wider uppercase px-3 block mb-2 flex items-center gap-1.5">
            <Briefcase className="w-3 h-3" />
            <span>Organiser Portal</span>
          </span>
          <nav className="flex flex-col gap-1">
            <NavLink to="/organiser/dashboard" className={navClass}>
              <LayoutDashboard className="w-4 h-4 text-slate-500" />
              <span>Organiser Dashboard</span>
            </NavLink>
            <NavLink to="/organiser/events" end className={navClass}>
              <Calendar className="w-4 h-4 text-slate-500" />
              <span>Manage Events</span>
            </NavLink>
            <NavLink to="/organiser/events/new" className={navClass}>
              <CalendarPlus className="w-4 h-4 text-slate-500" />
              <span>Create New Event</span>
            </NavLink>
          </nav>
        </div>
      )}

      {isAuthenticated && isSuperAdmin && (
        <div>
          <span className="text-[10px] font-bold text-slate-400 tracking-wider uppercase px-3 block mb-2 flex items-center gap-1.5">
            <ShieldCheck className="w-3 h-3" />
            <span>Super Admin Portal</span>
          </span>
          <nav className="flex flex-col gap-1">
            <NavLink to="/admin/dashboard" className={navClass}>
              <LayoutDashboard className="w-4 h-4 text-slate-500" />
              <span>System Analytics</span>
            </NavLink>
            <NavLink to="/admin/users" className={navClass}>
              <Users className="w-4 h-4 text-slate-500" />
              <span>User Management</span>
            </NavLink>
            <NavLink to="/admin/settings" className={navClass}>
              <Settings className="w-4 h-4 text-slate-500" />
              <span>System Configuration</span>
            </NavLink>
          </nav>
        </div>
      )}
    </aside>
  );
};
