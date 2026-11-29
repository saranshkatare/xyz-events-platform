import React, { createContext, useContext, useState, useEffect } from 'react';
import { UserProfile, UserRole, AuthResponse } from '../types';
import { apiClient } from '../services/api';

interface AuthContextType {
  user: UserProfile | null;
  role: UserRole | null;
  isAuthenticated: boolean;
  isLoading: boolean;
  isSuperAdmin: boolean;
  isOrganiser: boolean;
  login: (data: AuthResponse) => void;
  logout: () => void;
  updateUser: (updated: Partial<UserProfile>) => void;
}

const AuthContext = createContext<AuthContextType | undefined>(undefined);

export const AuthProvider: React.FC<{ children: React.ReactNode }> = ({ children }) => {
  const [user, setUser] = useState<UserProfile | null>(null);
  const [isLoading, setIsLoading] = useState<boolean>(true);

  useEffect(() => {
    const initializeAuth = async () => {
      const token = localStorage.getItem('xyz_auth_token');
      if (token) {
        try {
          const res = await apiClient.get<UserProfile>('/users/me');
          setUser(res.data);
        } catch {
          localStorage.removeItem('xyz_auth_token');
          localStorage.removeItem('xyz_refresh_token');
          setUser(null);
        }
      }
      setIsLoading(false);
    };

    initializeAuth();
  }, []);

  const login = (data: AuthResponse) => {
    localStorage.setItem('xyz_auth_token', data.token);
    localStorage.setItem('xyz_refresh_token', data.refreshToken);
    setUser({
      id: data.userId,
      email: data.email,
      fullName: data.fullName,
      role: data.role,
      isActive: true,
      createdAtUtc: new Date().toISOString(),
    });
  };

  const logout = () => {
    localStorage.removeItem('xyz_auth_token');
    localStorage.removeItem('xyz_refresh_token');
    setUser(null);
  };

  const updateUser = (updated: Partial<UserProfile>) => {
    setUser((prev) => (prev ? { ...prev, ...updated } : null));
  };

  const role = user?.role || null;
  const isAuthenticated = !!user;
  const isSuperAdmin = role === 'SuperAdmin';
  const isOrganiser = role === 'EventOrganiser' || isSuperAdmin;

  return (
    <AuthContext.Provider
      value={{
        user,
        role,
        isAuthenticated,
        isLoading,
        isSuperAdmin,
        isOrganiser,
        login,
        logout,
        updateUser,
      }}
    >
      {children}
    </AuthContext.Provider>
  );
};

export const useAuth = (): AuthContextType => {
  const context = useContext(AuthContext);
  if (!context) {
    throw new Error('useAuth must be used within an AuthProvider');
  }
  return context;
};
