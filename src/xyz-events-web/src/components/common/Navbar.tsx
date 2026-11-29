import React from 'react';
import { useAuth } from '../../context/AuthContext';
import { NotificationsPopover } from './NotificationsPopover';
import { LogOut } from 'lucide-react';

export const Navbar: React.FC = () => {
  const { user, isAuthenticated, logout } = useAuth();

  return (
    <header className="h-14 bg-white border-b border-slate-200 px-6 flex items-center justify-between sticky top-0 z-30">
      <div className="flex items-center gap-3">
        <div className="w-8 h-8 rounded-md bg-brand-700 flex items-center justify-center text-white font-bold text-sm tracking-wider shadow-sm">
          XYZ
        </div>
        <div>
          <span className="font-semibold text-sm text-slate-900 tracking-tight">XYZ Events</span>
          <span className="text-xs text-slate-500 ml-2 hidden sm:inline border-l border-slate-200 pl-2">
            Operations Management System
          </span>
        </div>
      </div>

      <div className="flex items-center gap-4">
        {isAuthenticated && user ? (
          <>
            <NotificationsPopover />
            <div className="h-4 w-px bg-slate-200" />
            <div className="flex items-center gap-2 text-right">
              <div>
                <p className="text-xs font-medium text-slate-900 leading-none">{user.fullName}</p>
                <p className="text-[11px] text-slate-500 mt-0.5">{user.email}</p>
              </div>
              <span className="inline-block px-2 py-0.5 text-[10px] font-semibold text-brand-700 bg-brand-50 border border-brand-200 rounded-md uppercase tracking-wider">
                {user.role}
              </span>
            </div>
            <button
              onClick={logout}
              className="text-slate-400 hover:text-slate-700 p-1.5 rounded-md hover:bg-slate-100 transition-colors"
              title="Sign Out"
            >
              <LogOut className="w-4 h-4" />
            </button>
          </>
        ) : (
          <div className="flex items-center gap-2">
            <a
              href="/login"
              className="text-xs font-medium text-slate-700 hover:text-slate-900 px-3 py-1.5 rounded-md hover:bg-slate-100 transition-colors"
            >
              Sign In
            </a>
            <a
              href="/register"
              className="text-xs font-medium text-white bg-brand-700 hover:bg-brand-800 px-3 py-1.5 rounded-md transition-colors"
            >
              Register
            </a>
          </div>
        )}
      </div>
    </header>
  );
};
