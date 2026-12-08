type Envelope<T> = {
  code?: number
  message?: string
  data?: T
}

export class ApiError extends Error {
  status: number

  constructor(message: string, status: number) {
    super(message)
    this.status = status
  }
}

async function read<T>(response: Response): Promise<T> {
  const body = (await response.json()) as Envelope<T>
  if (!response.ok || body.code !== 0) {
    throw new ApiError(body.message || '请求失败', response.status)
  }
  return body.data as T
}

export async function api<T>(path: string, init: RequestInit = {}): Promise<T> {
  const headers = new Headers(init.headers)
  if (init.body && !(init.body instanceof FormData)) headers.set('Content-Type', 'application/json')
  return read<T>(await fetch(path, { ...init, headers }))
}
