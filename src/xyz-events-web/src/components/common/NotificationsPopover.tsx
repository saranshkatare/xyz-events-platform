import React, { useState, useEffect } from 'react';
import { Bell, Check, Calendar, AlertCircle, RefreshCw } from 'lucide-react';
import { NotificationItem } from '../../types';
import { apiClient } from '../../services/api';

export const NotificationsPopover: React.FC = () => {
  const [isOpen, setIsOpen] = useState(false);
  const [notifications, setNotifications] = useState<NotificationItem[]>([]);
  const [unreadCount, setUnreadCount] = useState(0);

  const fetchNotifications = async () => {
    try {
      const res = await apiClient.get<NotificationItem[]>('/notifications/my');
      setNotifications(res.data);
      setUnreadCount(res.data.filter((n) => !n.isRead).length);
    } catch {
      // ignore in silent polling
    }
  };

  useEffect(() => {
    fetchNotifications();
    const interval = setInterval(fetchNotifications, 30000);
    return () => clearInterval(interval);
  }, []);

  const markAsRead = async (id: string) => {
    try {
      await apiClient.patch(`/notifications/${id}/read`);
      setNotifications((prev) =>
        prev.map((n) => (n.id === id ? { ...n, isRead: true } : n))
      );
      setUnreadCount((prev) => Math.max(0, prev - 1));
    } catch {
      // ignore
    }
  };

  return (
    <div className="relative">
      <button
        onClick={() => setIsOpen(!isOpen)}
        className="relative p-1.5 text-slate-500 hover:text-slate-800 hover:bg-slate-100 rounded-md transition-colors"
        title="Notifications"
      >
        <Bell className="w-5 h-5" />
        {unreadCount > 0 && (
          <span className="absolute top-1 right-1 w-2 h-2 bg-red-600 rounded-full"></span>
        )}
      </button>

      {isOpen && (
        <>
          <div
            className="fixed inset-0 z-40"
            onClick={() => setIsOpen(false)}
          ></div>
          <div className="absolute right-0 mt-2 w-80 bg-white border border-slate-200 rounded-md shadow-lg z-50 overflow-hidden text-left">
            <div className="p-3 border-b border-slate-200 flex items-center justify-between bg-slate-50">
              <span className="text-xs font-semibold text-slate-800 uppercase tracking-wider">
                Notifications ({unreadCount} unread)
              </span>
              <button
                onClick={fetchNotifications}
                className="text-slate-400 hover:text-slate-600 p-0.5 rounded"
                title="Refresh"
              >
                <RefreshCw className="w-3.5 h-3.5" />
              </button>
            </div>
            <div className="max-h-80 overflow-y-auto divide-y divide-slate-100">
              {notifications.length === 0 ? (
                <div className="p-4 text-xs text-slate-500 text-center">
                  No notifications recorded.
                </div>
              ) : (
                notifications.map((n) => (
                  <div
                    key={n.id}
                    className={`p-3 text-xs flex items-start gap-2.5 transition-colors ${
                      n.isRead ? 'bg-white' : 'bg-brand-50/50'
                    }`}
                  >
                    <div className="mt-0.5 text-slate-500">
                      {n.type === 'BookingConfirmation' && <Calendar className="w-4 h-4 text-emerald-700" />}
                      {n.type === 'WaitlistPromotion' && <Check className="w-4 h-4 text-amber-700" />}
                      {n.type === 'CancellationAlert' && <AlertCircle className="w-4 h-4 text-red-700" />}
                      {n.type === 'EventReminder' && <Bell className="w-4 h-4 text-brand-700" />}
                    </div>
                    <div className="flex-1">
                      <p className="text-slate-800 leading-relaxed">{n.message}</p>
                      <span className="text-[10px] text-slate-400 mt-1 block tabular-nums">
                        {new Date(n.createdAtUtc).toLocaleString()}
                      </span>
                    </div>
                    {!n.isRead && (
                      <button
                        onClick={() => markAsRead(n.id)}
                        className="text-brand-700 hover:text-brand-900 text-[10px] font-medium"
                      >
                        Read
                      </button>
                    )}
                  </div>
                ))
              )}
            </div>
          </div>
        </>
      )}
    </div>
  );
};
