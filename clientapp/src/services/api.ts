const rawBaseUrl = (import.meta.env.VITE_API_BASE_URL || '').trim()

const normalizedBaseUrl = rawBaseUrl.replace(/\/+$/, '')
const isDev = import.meta.env.DEV

export function apiUrl(path: string): string {
  const normalizedPath = path.startsWith('/') ? path : `/${path}`

  // In development, keep relative /api paths so Vite proxy handles backend port mapping.
  if (isDev) {
    return normalizedPath
  }

  // Outside development, optionally use absolute API base URL.
  return normalizedBaseUrl ? `${normalizedBaseUrl}${normalizedPath}` : normalizedPath
}
