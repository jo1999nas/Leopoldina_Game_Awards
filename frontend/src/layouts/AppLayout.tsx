import { Award, LogOut, Menu, Shield, Trophy, User, X } from 'lucide-react';
import { useState } from 'react';
import { Link, NavLink, Outlet, useNavigate } from 'react-router-dom';
import { useAuth } from '../contexts/AuthContext';

const navClass = ({ isActive }: { isActive: boolean }) =>
  `text-sm font-medium transition-colors ${
    isActive ? 'text-brand-400' : 'text-zinc-300 hover:text-brand-300'
  }`;

const mobileNavClass = ({ isActive }: { isActive: boolean }) =>
  `block rounded-lg px-3 py-2 text-sm font-medium transition-colors ${
    isActive
      ? 'bg-brand-500/15 text-brand-400'
      : 'text-zinc-300 hover:bg-zinc-900 hover:text-brand-300'
  }`;

export function AppLayout() {
  const { user, isAdmin, logout } = useAuth();
  const navigate = useNavigate();
  const [menuOpen, setMenuOpen] = useState(false);

  async function handleLogout() {
    setMenuOpen(false);
    await logout();
    navigate('/');
  }

  function closeMenu() {
    setMenuOpen(false);
  }

  return (
    <div className="min-h-screen flex flex-col bg-zinc-950 text-zinc-100">
      <header className="sticky top-0 z-20 border-b border-zinc-800/80 bg-zinc-950/90 backdrop-blur">
        <div className="mx-auto flex h-16 max-w-6xl items-center justify-between px-4">
          <Link to="/" onClick={closeMenu} className="flex items-center gap-2 font-bold tracking-tight">
            <Trophy className="h-6 w-6 shrink-0 text-brand-400" />
            <span className="text-lg sm:hidden">
              L<span className="text-brand-400">GA</span>
            </span>
            <span className="hidden text-lg sm:inline">
              Leopoldina <span className="text-brand-400">Game Awards</span>
            </span>
          </Link>

          <nav className="hidden md:flex items-center gap-6">
            <NavLink to="/" end className={navClass}>Início</NavLink>
            <NavLink to="/catalog" className={navClass}>Catálogo</NavLink>
            <NavLink to="/results" className={navClass}>Resultados</NavLink>
            {user && !isAdmin && (
              <NavLink to="/participations" className={navClass}>Minhas Participações</NavLink>
            )}
            {isAdmin && (
              <NavLink to="/admin" className={navClass}>
                <span className="inline-flex items-center gap-1">
                  <Shield className="h-3.5 w-3.5" /> Admin
                </span>
              </NavLink>
            )}
          </nav>

          <div className="flex items-center gap-2 sm:gap-3">
            {user ? (
              <>
                <span className="hidden sm:inline-flex items-center gap-1.5 text-xs text-zinc-400">
                  <User className="h-3.5 w-3.5 text-brand-400" />
                  {user.userName}
                </span>
                <button
                  onClick={handleLogout}
                  className="inline-flex items-center gap-1.5 rounded-lg border border-zinc-800 px-3 py-1.5 text-xs font-medium text-zinc-300 hover:border-zinc-700 hover:bg-zinc-900 cursor-pointer"
                >
                  <LogOut className="h-3.5 w-3.5" /> Sair
                </button>
              </>
            ) : (
              <>
                <Link
                  to="/login"
                  onClick={closeMenu}
                  className="rounded-lg px-2.5 py-1.5 text-sm font-medium text-zinc-300 hover:text-white"
                >
                  Entrar
                </Link>
                <Link
                  to="/register"
                  onClick={closeMenu}
                  className="rounded-lg bg-brand-500 px-3 py-1.5 text-sm font-semibold text-zinc-950 hover:bg-brand-400 transition-colors"
                >
                  Criar conta
                </Link>
              </>
            )}

            <button
              type="button"
              onClick={() => setMenuOpen((prev) => !prev)}
              aria-label={menuOpen ? 'Fechar menu' : 'Abrir menu'}
              aria-expanded={menuOpen}
              className="inline-flex items-center justify-center rounded-lg border border-zinc-800 p-2 text-zinc-300 hover:bg-zinc-900 hover:text-white md:hidden cursor-pointer"
            >
              {menuOpen ? <X className="h-5 w-5" /> : <Menu className="h-5 w-5" />}
            </button>
          </div>
        </div>

        {menuOpen && (
          <nav className="border-t border-zinc-800/80 bg-zinc-950 px-4 py-3 space-y-1 md:hidden">
            {user && (
              <div className="mb-2 flex items-center gap-2 border-b border-zinc-800/80 pb-2 px-3 text-xs text-zinc-400">
                <User className="h-3.5 w-3.5 text-brand-400" />
                <span>{user.userName}</span>
              </div>
            )}
            <NavLink to="/" end onClick={closeMenu} className={mobileNavClass}>Início</NavLink>
            <NavLink to="/catalog" onClick={closeMenu} className={mobileNavClass}>Catálogo</NavLink>
            <NavLink to="/results" onClick={closeMenu} className={mobileNavClass}>Resultados</NavLink>
            {user && !isAdmin && (
              <NavLink to="/participations" onClick={closeMenu} className={mobileNavClass}>
                Minhas Participações
              </NavLink>
            )}
            {isAdmin && (
              <NavLink to="/admin" onClick={closeMenu} className={mobileNavClass}>
                <span className="inline-flex items-center gap-1.5">
                  <Shield className="h-3.5 w-3.5" /> Admin
                </span>
              </NavLink>
            )}
          </nav>
        )}
      </header>

      <main className="mx-auto w-full max-w-6xl flex-1 px-4 py-8">
        <Outlet />
      </main>

      <footer className="border-t border-zinc-900 py-6 text-center text-xs text-zinc-500">
        <span className="inline-flex items-center gap-1.5">
          <Award className="h-3.5 w-3.5 text-brand-500/70" />
          Leopoldina Game Awards — Votação democrática e sigilosa
        </span>
      </footer>
    </div>
  );
}