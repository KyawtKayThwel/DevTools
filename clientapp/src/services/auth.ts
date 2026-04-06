import { reactive } from 'vue'
import { apiUrl } from './api'

type AuthUser = {
  id: number
  username: string
}

type AuthState = {
  token: string
  user: AuthUser | null
}

const savedToken = localStorage.getItem('devutils_token') || ''
const savedUser = localStorage.getItem('devutils_user')

export const authState = reactive<AuthState>({
  token: savedToken,
  user: savedUser ? JSON.parse(savedUser) as AuthUser : null
})

function persistAuth(token: string, user: AuthUser | null) {
  authState.token = token
  authState.user = user

  if (token) {
    localStorage.setItem('devutils_token', token)
  } else {
    localStorage.removeItem('devutils_token')
  }

  if (user) {
    localStorage.setItem('devutils_user', JSON.stringify(user))
  } else {
    localStorage.removeItem('devutils_user')
  }
}

export function getAuthHeader(): Record<string, string> {
  if (!authState.token) {
    return {}
  }

  return {
    Authorization: `Bearer ${authState.token}`
  }
}

export async function register(username: string, password: string) {
  const res = await fetch(apiUrl('/api/Auth/register'), {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ username, password })
  })

  const data = await res.json()
  if (!res.ok) {
    throw new Error(data.error || 'Failed to register')
  }

  persistAuth(data.token, data.user)
  return data
}

export async function login(username: string, password: string) {
  const res = await fetch(apiUrl('/api/Auth/login'), {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ username, password })
  })

  const data = await res.json()
  if (!res.ok) {
    throw new Error(data.error || 'Failed to login')
  }

  persistAuth(data.token, data.user)
  return data
}

export async function logout() {
  try {
    if (authState.token) {
      await fetch(apiUrl('/api/Auth/logout'), {
        method: 'POST',
        headers: {
          ...getAuthHeader()
        }
      })
    }
  } finally {
    persistAuth('', null)
  }
}
