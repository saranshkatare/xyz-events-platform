import React, { useState } from 'react';
import { useAuth } from '../../context/AuthContext';
import { apiClient } from '../../services/api';
import { UserProfile } from '../../types';
import { Button } from '../../components/common/Button';
import { User, CheckCircle2 } from 'lucide-react';

export const ProfilePage: React.FC = () => {
  const { user, updateUser } = useAuth();
  const [fullName, setFullName] = useState(user?.fullName || '');
  const [loading, setLoading] = useState(false);
  const [success, setSuccess] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setLoading(true);
    setError(null);
    setSuccess(false);

    try {
      const res = await apiClient.put<UserProfile>('/users/me', { fullName });
      updateUser({ fullName: res.data.fullName });
      setSuccess(true);
    } catch (err: unknown) {
      const apiErr = err as { response?: { data?: { detail?: string } } };
      setError(apiErr.response?.data?.detail || 'Failed to update profile.');
    } finally {
      setLoading(false);
    }
  };

  if (!user) return null;

  return (
    <div className="max-w-xl mx-auto space-y-6">
      <div className="border-b border-slate-200 pb-5">
        <h1 className="text-xl font-bold text-slate-900 tracking-tight">User Profile</h1>
        <p className="text-xs text-slate-500 mt-1">
          Manage your personal information and view assigned role credentials.
        </p>
      </div>

      <div className="bg-white rounded-md border border-slate-200 p-6 shadow-sm space-y-6">
        <div className="flex items-center gap-4 pb-6 border-b border-slate-100">
          <div className="w-12 h-12 bg-slate-100 rounded-md flex items-center justify-center text-slate-600">
            <User className="w-6 h-6" />
          </div>
          <div>
            <h2 className="text-sm font-bold text-slate-900">{user.fullName}</h2>
            <p className="text-xs text-slate-500">{user.email}</p>
            <span className="inline-block px-2 py-0.5 text-[10px] font-semibold text-brand-700 bg-brand-50 border border-brand-200 rounded mt-1 uppercase tracking-wider">
              {user.role}
            </span>
          </div>
        </div>

        {success && (
          <div className="p-3 bg-emerald-50 border border-emerald-200 rounded-md text-xs text-emerald-800 flex items-center gap-2">
            <CheckCircle2 className="w-4 h-4 text-emerald-600" />
            <span>Profile name updated successfully.</span>
          </div>
        )}

        {error && (
          <div className="p-3 bg-red-50 border border-red-200 rounded-md text-xs text-red-800">
            {error}
          </div>
        )}

        <form onSubmit={handleSubmit} className="space-y-4">
          <div>
            <label className="block text-xs font-semibold text-slate-700 mb-1">
              Full Name
            </label>
            <input
              type="text"
              required
              value={fullName}
              onChange={(e) => setFullName(e.target.value)}
              className="w-full text-xs px-3 py-2 border border-slate-200 rounded-md focus:outline-none focus:ring-1 focus:ring-brand-700 bg-white"
            />
          </div>

          <div>
            <label className="block text-xs font-semibold text-slate-700 mb-1">
              Email Address (Immutable)
            </label>
            <input
              type="text"
              disabled
              value={user.email}
              className="w-full text-xs px-3 py-2 border border-slate-200 rounded-md bg-slate-50 text-slate-500 cursor-not-allowed"
            />
          </div>

          <div>
            <label className="block text-xs font-semibold text-slate-700 mb-1">
              Account Created
            </label>
            <input
              type="text"
              disabled
              value={new Date(user.createdAtUtc).toLocaleString()}
              className="w-full text-xs px-3 py-2 border border-slate-200 rounded-md bg-slate-50 text-slate-500 cursor-not-allowed tabular-nums"
            />
          </div>

          <div className="pt-2">
            <Button type="submit" isLoading={loading} size="sm">
              Save Profile Changes
            </Button>
          </div>
        </form>
      </div>
    </div>
  );
};
