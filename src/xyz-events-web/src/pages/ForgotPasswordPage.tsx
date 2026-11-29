import React, { useState } from 'react';
import { Link } from 'react-router-dom';
import { apiClient } from '../services/api';
import { Button } from '../components/common/Button';

export const ForgotPasswordPage: React.FC = () => {
  const [email, setEmail] = useState('');
  const [loading, setLoading] = useState(false);
  const [submitted, setSubmitted] = useState(false);

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setLoading(true);
    try {
      await apiClient.post('/auth/forgot-password', { email });
    } catch {
      // ignore
    } finally {
      setLoading(false);
      setSubmitted(true);
    }
  };

  return (
    <div className="max-w-md mx-auto mt-12 bg-white rounded-md border border-slate-200 p-8 shadow-sm">
      <div className="mb-6 border-b border-slate-100 pb-4">
        <h1 className="text-lg font-bold text-slate-900 tracking-tight">Forgot Password</h1>
        <p className="text-xs text-slate-500 mt-1">
          Enter your registered email address to receive password reset instructions.
        </p>
      </div>

      {submitted ? (
        <div className="space-y-4">
          <div className="p-4 bg-emerald-50 border border-emerald-200 rounded-md text-xs text-emerald-800">
            If an account is associated with this email address, password reset instructions have been dispatched.
          </div>
          <Link
            to="/login"
            className="block text-center text-xs text-brand-700 font-semibold hover:text-brand-900"
          >
            Return to Sign In
          </Link>
        </div>
      ) : (
        <form onSubmit={handleSubmit} className="space-y-4">
          <div>
            <label className="block text-xs font-semibold text-slate-700 mb-1">
              Email Address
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

          <Button type="submit" isLoading={loading} className="w-full py-2.5 text-xs font-semibold">
            Send Reset Instructions
          </Button>

          <div className="text-center pt-2">
            <Link to="/login" className="text-xs text-slate-500 hover:text-slate-800">
              Cancel
            </Link>
          </div>
        </form>
      )}
    </div>
  );
};
