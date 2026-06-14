import { BrowserRouter, Routes, Route, Navigate } from 'react-router-dom';
import { useAuth } from '../contexts/AuthContext';
import LoginPage from '../pages/LoginPage';
import HomePage from '../pages/HomePage';
import CreateEntityPage from '../pages/CreateEntityPage';
import RecordListPage from '../pages/RecordListPage';
import DynamicRecordPage from '../pages/DynamicRecordPage';
import PageDesignerPage from '../pages/PageDesignerPage';
import WorkspaceDesignerPage from '../pages/WorkspaceDesignerPage';
import PackageManagerPage from '../pages/PackageManagerPage';

function RequireAuth({ children }: { children: JSX.Element }) {
  const { isAuthenticated } = useAuth();
  return isAuthenticated ? children : <Navigate to="/login" replace />;
}

function Auth({ children }: { children: JSX.Element }) {
  return <RequireAuth>{children}</RequireAuth>;
}

export default function AppRouter() {
  return (
    <BrowserRouter>
      <Routes>
        <Route path="/login" element={<LoginPage />} />
        <Route path="/" element={<Auth><HomePage /></Auth>} />

        {/* Developer tool / Package Manager */}
        <Route path="/dev" element={<Auth><PackageManagerPage /></Auth>} />
        <Route path="/dev/entities/new" element={<Auth><CreateEntityPage /></Auth>} />
        <Route path="/dev/workspace" element={<Auth><WorkspaceDesignerPage /></Auth>} />

        {/* Records */}
        <Route path="/entities/:name/records" element={<Auth><RecordListPage /></Auth>} />
        <Route path="/entities/:name/records/new" element={<Auth><DynamicRecordPage /></Auth>} />
        <Route path="/entities/:name/records/:id/edit" element={<Auth><DynamicRecordPage /></Auth>} />

        {/* Page Designer */}
        <Route path="/entities/:name/designer" element={<Auth><PageDesignerPage /></Auth>} />
        <Route path="/entities/:name/designer/:pageId" element={<Auth><PageDesignerPage /></Auth>} />

        <Route path="*" element={<Navigate to="/" replace />} />
      </Routes>
    </BrowserRouter>
  );
}
