import { afterEach, describe, expect, it, vi } from 'vitest'
import { getCatalogQuestions } from '@/api/catalog'
import { api, ApiError } from '@/api/http'

afterEach(() => {
  vi.unstubAllGlobals()
  vi.restoreAllMocks()
})

describe('HTTP errors', () => {
  it('preserves a structured API error', async () => {
    vi.stubGlobal(
      'fetch',
      vi.fn().mockResolvedValue(
        new Response(JSON.stringify({ error: 'Проверка API' }), {
          status: 400,
          headers: { 'Content-Type': 'application/json' },
        }),
      ),
    )

    await expect(api.get('/api/test')).rejects.toMatchObject<ApiError>({
      status: 400,
      message: 'Проверка API',
      kind: 'http',
    })
  })

  it('turns a network rejection into an explicit network error', async () => {
    vi.stubGlobal('fetch', vi.fn().mockRejectedValue(new TypeError('offline')))
    await expect(api.get('/api/test')).rejects.toMatchObject<ApiError>({
      status: 0,
      kind: 'network',
    })
  })
})

describe('catalog query', () => {
  it('normalizes search and includes pagination parameters', async () => {
    const fetchMock = vi.fn().mockResolvedValue(
      new Response(JSON.stringify({ items: [], page: 3, pageSize: 20, totalCount: 0 }), {
        status: 200,
      }),
    )
    vi.stubGlobal('fetch', fetchMock)

    await getCatalogQuestions({ search: '  длинный поиск  ', topicId: 7, page: 3, pageSize: 20 })

    expect(fetchMock).toHaveBeenCalledOnce()
    expect(fetchMock.mock.calls[0]?.[0]).toBe(
      '/api/catalog/questions?search=%D0%B4%D0%BB%D0%B8%D0%BD%D0%BD%D1%8B%D0%B9+%D0%BF%D0%BE%D0%B8%D1%81%D0%BA&topicId=7&page=3&pageSize=20',
    )
  })
})
