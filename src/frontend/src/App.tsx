import { lazy, Suspense } from 'react';
import { createBrowserRouter, RouterProvider } from 'react-router-dom';

import { AppLayout } from './layout/AppLayout';
import { AdminPage } from './pages/admin/AdminPage';
import { OpenModalRoute } from './components/OpenModalRoute';
import { AuthCallbackPage } from './pages/AuthCallbackPage';
import { MyReportsPage } from './pages/MyReportsPage';
import { ResetPasswordPage } from './pages/ResetPasswordPage';

const MapPage = lazy(() => import('./pages/MapPage').then((m) => ({ default: m.MapPage })));

const router = createBrowserRouter([
  {
    element: <AppLayout />,
    children: [
      {
        path: '/',
        element: (
          <Suspense fallback={<div className="map-placeholder" />}>
            <MapPage />
          </Suspense>
        ),
      },
      { path: '/login', element: <OpenModalRoute modal="login" /> },
      { path: '/register', element: <OpenModalRoute modal="register" /> },
      { path: '/auth/callback', element: <AuthCallbackPage /> },
      { path: '/reset-password', element: <ResetPasswordPage /> },
      { path: '/my-reports', element: <MyReportsPage /> },
      { path: '/admin', element: <AdminPage /> },
      { path: '/legal/:doc', element: <OpenModalRoute modal="legal" /> },
    ],
  },
]);

export default function App() {
  return <RouterProvider router={router} />;
}
