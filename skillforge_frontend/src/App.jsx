import { useEffect, useState } from 'react';
import { BrowserRouter, Navigate, Route, Routes } from 'react-router-dom';
import { AuthProvider } from './auth/AuthContext';
import { appConfig } from './config';
import AppLayout from './layouts/AppLayout';
import { Login, Register } from './pages/AuthPages';
import Dashboard from './pages/Dashboard';
import Courses from './pages/Courses';
import CourseDetails from './pages/CourseDetails';
import CourseForm from './pages/CourseForm';
import AdminTeachers from './pages/AdminTeachers';
import Profile from './pages/Profile';
import { NotFound, Unauthorized } from './pages/Misc';
import ProtectedRoute from './routes/ProtectedRoute';

function Application() {
  const [theme, setTheme] = useState('light');
  useEffect(() => {
    document.documentElement.dataset.theme = theme;
    document.documentElement.style.colorScheme = theme;
    localStorage.setItem(appConfig.themeStorageKey, theme);
  }, [theme]);
  const toggleTheme = () => setTheme((value) => value === 'dark' ? 'light' : 'dark');
  return <AuthProvider><Routes>
    <Route path="/login" element={<Login />} /><Route path="/register" element={<Register />} />
    <Route element={<ProtectedRoute />}><Route element={<AppLayout theme={theme} onToggleTheme={toggleTheme} />}>
      <Route path="/" element={<Navigate to="/dashboard" replace />} /><Route path="/dashboard" element={<Dashboard />} />
      <Route element={<ProtectedRoute roles={['Student', 'Teacher']} />}><Route path="/courses" element={<Courses />} /><Route path="/courses/:id" element={<CourseDetails />} /></Route>
      <Route element={<ProtectedRoute roles={['Teacher']} />}><Route path="/courses/new" element={<CourseForm />} /><Route path="/courses/:id/edit" element={<CourseForm mode="edit" />} /></Route>
      <Route element={<ProtectedRoute roles={['Admin']} />}><Route path="/admin/teachers" element={<AdminTeachers />} /></Route>
      <Route path="/profile" element={<Profile />} /><Route path="/unauthorized" element={<Unauthorized />} /><Route path="*" element={<NotFound />} />
    </Route></Route>
  </Routes></AuthProvider>;
}

export default function App() { return <BrowserRouter><Application /></BrowserRouter>; }
