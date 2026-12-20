import { BrowserRouter, Route, Routes } from 'react-router-dom';
import { ProtectedRoute } from './components/ProtectedRoute';
import { AuthProvider } from './contexts/AuthContext';
import { AppLayout } from './layouts/AppLayout';
import { LoginPage } from './pages/LoginPage';
import { RegisterPage } from './pages/RegisterPage';

function Placeholder({ title }: { title: string }) {
  return (
    <div className="rounded-2xl border border-zinc-800 bg-zinc-900/50 p-8">
      <h1 className="text-2xl font-bold text-amber-400">{title}</h1>
      <p className="mt-2 text-sm text-zinc-400">Em construção no próximo passo.</p>
    </div>
  );
}

export default function App() {
  return (
    <BrowserRouter>
      <AuthProvider>
        <Routes>
          <Route element={<AppLayout />}>
            <Route path="/" element={<Placeholder title="Leopoldina Game Awards" />} />
            <Route path="/catalog" element={<Placeholder title="Catálogo" />} />
            <Route path="/results" element={<Placeholder title="Resultados" />} />
            <Route path="/login" element={<LoginPage />} />
            <Route path="/register" element={<RegisterPage />} />

            <Route element={<ProtectedRoute />}>
              <Route path="/participations" element={<Placeholder title="Minhas Participações" />} />
            </Route>

            <Route element={<ProtectedRoute requireAdmin />}>
              <Route path="/admin" element={<Placeholder title="Painel Administrativo" />} />
            </Route>
          </Route>
        </Routes>
      </AuthProvider>
    </BrowserRouter>
  );
}