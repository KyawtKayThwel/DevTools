import { getAuthHeader } from './auth'
import { apiUrl } from './api'

export type SaveResultPayload = {
  toolType: string
  title: string
  input: string
  output: string
}

export async function saveResult(payload: SaveResultPayload) {
  const headers: Record<string, string> = {
    'Content-Type': 'application/json',
    ...getAuthHeader()
  }

  const res = await fetch(apiUrl('/api/SavedResults'), {
    method: 'POST',
    headers,
    body: JSON.stringify(payload)
  })

  const data = await res.json()
  if (!res.ok) {
    throw new Error(data.error || 'Failed to save result')
  }

  return data
}

export async function getSavedResults() {
  const headers: Record<string, string> = {
    ...getAuthHeader()
  }

  const res = await fetch(apiUrl('/api/SavedResults'), {
    method: 'GET',
    headers
  })

  const data = await res.json()
  if (!res.ok) {
    throw new Error(data.error || 'Failed to load saved results')
  }

  return data as Array<{
    id: number
    toolType: string
    title: string
    input: string
    output: string
    createdAt: string
  }>
}

export async function deleteSavedResult(id: number) {
  const headers: Record<string, string> = {
    ...getAuthHeader()
  }

  const res = await fetch(apiUrl(`/api/SavedResults/${id}`), {
    method: 'DELETE',
    headers
  })

  const data = await res.json()
  if (!res.ok) {
    throw new Error(data.error || 'Failed to delete saved result')
  }

  return data
}
