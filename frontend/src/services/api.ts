export class ApiError extends Error {
  status: number;
  details?: string[];

  constructor(message: string, status: number, details?: string[]) {
    super(message);
    this.status = status;
    this.details = details;
  }
}

function getCookie(name: string): string | null {
  const match = document.cookie.match(new RegExp(`(^| )${name}=([^;]+)`));
  return match ? decodeURIComponent(match[2]) : null;
}

export async function refreshCsrfToken(): Promise<string> {
  await fetch('/api/auth/csrf', { credentials: 'include' });
  return getCookie('XSRF-TOKEN') ?? '';
}

async function ensureCsrfToken(): Promise<string> {
  return getCookie('XSRF-TOKEN') ?? (await refreshCsrfToken());
}

export async function apiRequest<T>(path: string, init: RequestInit = {}): Promise<T> {
  const method = (init.method ?? 'GET').toUpperCase();
  const headers = new Headers(init.headers);

  if (init.body && !headers.has('Content-Type')) {
    headers.set('Content-Type', 'application/json');
  }

  if (!['GET', 'HEAD', 'OPTIONS'].includes(method)) {
    const csrf = await ensureCsrfToken();
    if (csrf) headers.set('X-XSRF-TOKEN', csrf);
  }

  const res = await fetch(path, {
    ...init,
    method,
    headers,
    credentials: 'include',
  });

  if (!res.ok) {
    let message = `Erro ${res.status}`;
    let details: string[] | undefined;

    try {
      const problem = await res.json();
      if (problem.title) message = problem.title;
      if (problem.errors) {
        details = Object.values(problem.errors).flat() as string[];
        if (details.length > 0 && message.startsWith('One or more')) {
          message = details[0];
        }
      }
    } catch {
      // corpo não é JSON
    }

    throw new ApiError(message, res.status, details);
  }

  if (res.status === 204) {
    return undefined as T;
  }

  return (await res.json()) as T;
}