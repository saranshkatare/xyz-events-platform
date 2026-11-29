import React, { useState, useEffect } from 'react';
import { apiClient } from '../../services/api';
import { ApplicationSettingItem } from '../../types';
import { Button } from '../../components/common/Button';
import { Modal } from '../../components/common/Modal';
import { Edit2, CheckCircle2 } from 'lucide-react';

export const ApplicationSettingsPage: React.FC = () => {
  const [settings, setSettings] = useState<ApplicationSettingItem[]>([]);
  const [loading, setLoading] = useState(true);
  const [editingSetting, setEditingSetting] = useState<ApplicationSettingItem | null>(null);
  const [editValue, setEditValue] = useState('');
  const [editDesc, setEditDesc] = useState('');
  const [updating, setUpdating] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [success, setSuccess] = useState<string | null>(null);

  const fetchSettings = async () => {
    setLoading(true);
    try {
      const res = await apiClient.get<ApplicationSettingItem[]>('/admin/settings');
      setSettings(res.data);
    } catch {
      setError('Failed to load application settings.');
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    fetchSettings();
  }, []);

  const openEditModal = (s: ApplicationSettingItem) => {
    setEditingSetting(s);
    setEditValue(s.value);
    setEditDesc(s.description);
    setError(null);
    setSuccess(null);
  };

  const handleSaveSetting = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!editingSetting) return;
    setUpdating(true);
    setError(null);

    try {
      const res = await apiClient.put<ApplicationSettingItem>(
        `/admin/settings/${encodeURIComponent(editingSetting.key)}`,
        {
          value: editValue.trim(),
          description: editDesc.trim(),
        }
      );

      setSettings((prev) =>
        prev.map((s) => (s.key === editingSetting.key ? res.data : s))
      );
      setEditingSetting(null);
      setSuccess(`Setting '${editingSetting.key}' updated successfully.`);
    } catch (err: unknown) {
      const apiErr = err as { response?: { data?: { detail?: string } } };
      setError(apiErr.response?.data?.detail || 'Failed to update setting.');
    } finally {
      setUpdating(false);
    }
  };

  return (
    <div className="space-y-6">
      <div className="border-b border-slate-200 pb-5">
        <h1 className="text-xl font-bold text-slate-900 tracking-tight">Application Settings</h1>
        <p className="text-xs text-slate-500 mt-1">
          Configure enterprise platform parameters, operational thresholds, and notification sender addresses.
        </p>
      </div>

      {success && (
        <div className="p-3 bg-emerald-50 border border-emerald-200 rounded-md text-xs text-emerald-800 flex items-center gap-2">
          <CheckCircle2 className="w-4 h-4 text-emerald-600" />
          <span>{success}</span>
        </div>
      )}

      {error && (
        <div className="p-3 bg-red-50 border border-red-200 rounded-md text-xs text-red-800">
          {error}
        </div>
      )}

      {loading ? (
        <div className="p-12 text-center text-xs text-slate-500 bg-white rounded-md border border-slate-200">
          Loading system settings...
        </div>
      ) : settings.length === 0 ? (
        <div className="p-12 text-center text-xs text-slate-500 bg-white rounded-md border border-slate-200">
          No system settings found.
        </div>
      ) : (
        <div className="bg-white rounded-md border border-slate-200 overflow-hidden shadow-sm">
          <table className="w-full text-left border-collapse text-xs">
            <thead>
              <tr className="border-b border-slate-200 bg-slate-50 text-slate-600 font-semibold">
                <th className="py-3 px-4">Configuration Key</th>
                <th className="py-3 px-4">Configured Value</th>
                <th className="py-3 px-4">Description</th>
                <th className="py-3 px-4">Last Updated</th>
                <th className="py-3 px-4 text-right">Actions</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-slate-100">
              {settings.map((s) => (
                <tr key={s.id} className="hover:bg-slate-50/50 transition-colors">
                  <td className="py-3 px-4 font-mono text-slate-900 font-semibold">
                    {s.key}
                  </td>
                  <td className="py-3 px-4">
                    <span className="font-mono bg-slate-100 px-2 py-0.5 rounded text-slate-800 border border-slate-200">
                      {s.value}
                    </span>
                  </td>
                  <td className="py-3 px-4 text-slate-600">{s.description}</td>
                  <td className="py-3 px-4 text-slate-500 tabular-nums">
                    {new Date(s.updatedAtUtc).toLocaleString()}
                  </td>
                  <td className="py-3 px-4 text-right">
                    <button
                      onClick={() => openEditModal(s)}
                      className="text-brand-700 hover:text-brand-900 font-medium inline-flex items-center gap-1"
                    >
                      <Edit2 className="w-3.5 h-3.5" />
                      <span>Edit</span>
                    </button>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}

      {/* Edit Setting Modal */}
      <Modal
        isOpen={!!editingSetting}
        onClose={() => setEditingSetting(null)}
        title={`Edit Setting: ${editingSetting?.key}`}
      >
        <form onSubmit={handleSaveSetting} className="space-y-4">
          <div>
            <label className="block text-xs font-semibold text-slate-700 mb-1">
              Configuration Value
            </label>
            <input
              type="text"
              required
              value={editValue}
              onChange={(e) => setEditValue(e.target.value)}
              className="w-full text-xs px-3 py-2 border border-slate-200 rounded-md focus:outline-none focus:ring-1 focus:ring-brand-700 font-mono bg-white"
            />
          </div>

          <div>
            <label className="block text-xs font-semibold text-slate-700 mb-1">
              Description
            </label>
            <textarea
              rows={3}
              value={editDesc}
              onChange={(e) => setEditDesc(e.target.value)}
              className="w-full text-xs px-3 py-2 border border-slate-200 rounded-md focus:outline-none focus:ring-1 focus:ring-brand-700 bg-white"
            />
          </div>

          <div className="flex items-center justify-end gap-2 pt-2 border-t border-slate-100">
            <Button
              type="button"
              variant="secondary"
              size="sm"
              onClick={() => setEditingSetting(null)}
              disabled={updating}
            >
              Cancel
            </Button>
            <Button type="submit" size="sm" isLoading={updating}>
              Save Setting
            </Button>
          </div>
        </form>
      </Modal>
    </div>
  );
};
