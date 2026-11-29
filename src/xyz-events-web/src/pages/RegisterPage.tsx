import React, { useState } from 'react';
import { useNavigate, Link } from 'react-router-dom';
import { useAuth } from '../context/AuthContext';
import { apiClient } from '../services/api';
import { AuthResponse } from '../types';
import { Button } from '../components/common/Button';

export const RegisterPage: React.FC = () => {
  const navigate = useNavigate();
  const { login } = useAuth();

  const [fullName, setFullName] = useState('');
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [role, setRole] = useState<'Participant' | 'EventOrganiser'>('Participant');
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setError(null);
    setLoading(true);

    try {
      const res = await apiClient.post<AuthResponse>('/auth/register', {
        fullName,
        email,
        password,
        role,
      });

      login(res.data);
      navigate('/');
    } catch (err: unknown) {
      const apiErr = err as {
        response?: { data?: { detail?: string; errors?: Record<string, string[]> } };
      };
      const detail = apiErr.response?.data?.detail;
      const errors = apiErr.response?.data?.errors;

      if (errors) {
        const firstErr = Object.values(errors).flat()[0];
        setError(firstErr || 'Validation failed.');
      } else {
        setError(detail || 'Registration failed. Please check your details.');
      }
    } finally {
      setLoading(false);
    }
  };

  return (
    <div className="max-w-md mx-auto mt-8 bg-white rounded-md border border-slate-200 p-8 shadow-sm">
      <div className="mb-6 border-b border-slate-100 pb-4">
        <h1 className="text-lg font-bold text-slate-900 tracking-tight">Create an Account</h1>
        <p className="text-xs text-slate-500 mt-1">
          Register to browse internal programs, book events, or organise company sessions.
        </p>
      </div>

      {error && (
        <div className="mb-4 p-3 bg-red-50 border border-red-200 rounded-md text-xs text-red-800">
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
            placeholder="John Doe"
          />
        </div>

        <div>
          <label className="block text-xs font-semibold text-slate-700 mb-1">
            Corporate Email Address
          </label>
          <input
            type="email"
            required
            value={email}
            onChange={(e) => setEmail(e.target.value)}
            className="w-full text-xs px-3 py-2 border border-slate-200 rounded-md focus:outline-none focus:ring-1 focus:ring-brand-700 bg-white"
            placeholder="name@company.com"
          />
        </div>

        <div>
          <label className="block text-xs font-semibold text-slate-700 mb-1">
            Password (Min 8 chars, uppercase, lowercase, digit, special char)
          </label>
          <input
            type="password"
            required
            value={password}
            onChange={(e) => setPassword(e.target.value)}
            className="w-full text-xs px-3 py-2 border border-slate-200 rounded-md focus:outline-none focus:ring-1 focus:ring-brand-700 bg-white"
            placeholder="••••••••"
          />
        </div>

        <div>
          <label className="block text-xs font-semibold text-slate-700 mb-1">
            Account Type
          </label>
          <select
            value={role}
            onChange={(e) => setRole(e.target.value as 'Participant' | 'EventOrganiser')}
            className="w-full text-xs px-3 py-2 border border-slate-200 rounded-md focus:outline-none focus:ring-1 focus:ring-brand-700 bg-white text-slate-800"
          >
            <option value="Participant">Participant (Attend & Book Events)</option>
            <option value="EventOrganiser">Event Organiser (Create & Manage Sessions)</option>
          </select>
        </div>

        <Button type="submit" isLoading={loading} className="w-full py-2.5 text-xs font-semibold">
          Create Account
        </Button>
      </form>

      <div className="mt-6 pt-4 border-t border-slate-100 text-center text-xs text-slate-500">
        Already registered?{' '}
        <Link to="/login" className="text-brand-700 font-semibold hover:text-brand-900">
          Sign In
        </Link>
      </div>
    </div>
  );
};
