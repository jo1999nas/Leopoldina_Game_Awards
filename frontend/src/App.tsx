import { BrowserRouter, Route, Routes } from 'react-router-dom';
import { ProtectedRoute } from './components/ProtectedRoute';
import { AuthProvider } from './contexts/AuthContext';
import { AppLayout } from './layouts/AppLayout';
import { CatalogPage } from './pages/CatalogPage';
import { ElectionVotePage } from './pages/ElectionVotePage';
import { HomePage } from './pages/HomePage';
import { LoginPage } from './pages/LoginPage';
import { ParticipationsPage } from './pages/ParticipationsPage';
import { RegisterPage } from './pages/RegisterPage';
import { ResultsPage } from './pages/ResultsPage';

function AdminPlaceholder() {
  return (
    <div className="rounded-2xl border border-zinc-800 bg-zinc-900/50 p-8">
      <h1 className="text-2xl font-bold text-amber-400">Painel Administrativo</h1>
      <p className="mt-2 text-sm text-zinc-400">Será implementado no passo 8C.</p>
    </div>
  );
}

export default function App() {
  return (
    <BrowserRouter>
      <AuthProvider>
        <Routes>
          <Route element={<AppLayout />}>
            <Route path="/" element={<HomePage />} />
            <Route path="/catalog" element={<CatalogPage />} />
            <Route path="/results" element={<ResultsPage />} />
            <Route path="/elections/:id" element={<ElectionVotePage />} />
            <Route path="/login" element={<LoginPage />} />
            <Route path="/register" element={<RegisterPage />} />

            <Route element={<ProtectedRoute />}>
              <Route path="/participations" element={<ParticipationsPage />} />
            </Route>

            <Route element={<ProtectedRoute requireAdmin />}>
              <Route path="/admin" element={<AdminPlaceholder />} />
            </Route>
          </Route>
        </Routes>
      </AuthProvider>
    </BrowserRouter>
  );
}