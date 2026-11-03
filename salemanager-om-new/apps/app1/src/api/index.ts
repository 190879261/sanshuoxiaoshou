import axios from 'axios'
// import qs from 'qs'

const tokenHeadName = import.meta.env.VITE_APP_TOKEN_HEAD_NAME || 'Token'

// 请求重试配置
const MAX_RETRY_COUNT = 3 // 最大重试次数
const RETRY_DELAY = 1000 // 重试延迟时间（毫秒）

// 扩展 AxiosRequestConfig 类型
declare module 'axios' {
  export interface AxiosRequestConfig {
    retry?: boolean
    retryCount?: number
    fake?: boolean
  }
}

const api = axios.create({
  baseURL: (import.meta.env.DEV && import.meta.env.VITE_ENABLE_PROXY) ? '/proxy/' : import.meta.env.VITE_APP_API_BASEURL,
  timeout: 1000 * 60,
  responseType: 'json',
})

api.interceptors.request.use(
  (request) => {
    // 如果设置了 fake 属性，强制使用 fake 的 baseURL
    if (request.fake) {
      request.baseURL = '/fake/'
    }
    // 全局拦截请求发送前提交的参数
    const appSettingsStore = useAppSettingsStore()
    const appAccountStore = useAppAccountStore()
    // 设置请求头
    if (request.headers) {
      request.headers['Accept-Language'] = appSettingsStore.lang
      request.headers.from = 'OM'
      if (appAccountStore.isLogin) {
        request.headers[tokenHeadName] = `Bearer ${appAccountStore.token}`
      }
    }
    // 是否将 POST 请求参数进行字符串化处理
    if (request.method === 'post') {
      // request.data = qs.stringify(request.data, {
      //   arrayFormat: 'brackets',
      // })
    }
    return request
  },
)

// 处理错误信息的函数
function handleError(error: any) {
  if (error.status === 401) {
    useAppAccountStore().requestLogout()
  }
  else {
    useFaToast().error('Error', {
      description: error.message,
    })
  }
  return Promise.reject(error)
}

api.interceptors.response.use(
  (response) => {
    const hideErrorDialog = response.config?.headers?.hideErrorDialog === true

    if (typeof response.data === 'object') {
      const { StatusCode, Succeeded, Errors } = response.data

      // 接口业务层错误（HTTP 200 但业务失败）
      if (Succeeded === false) {
        // 401 Token 无效或过期
        if (StatusCode === 401) {
          useAppAccountStore().requestLogout()
          return Promise.reject(response.data)
        }

        // 提取错误信息
        let errorMsg = ''
        if (typeof Errors === 'string') {
          // 400 客户端错误 / 500 服务器错误
          errorMsg = Errors
        }
        else if (typeof Errors === 'object' && Errors !== null) {
          // 表单校验错误，取第一条
          const firstKey = Object.keys(Errors)[0]
          const firstMessages = Errors[firstKey]
          errorMsg = Array.isArray(firstMessages) ? firstMessages[0] : String(firstMessages)
        }

        if (!hideErrorDialog && errorMsg) {
          useFaToast().warning('Warning', {
            description: errorMsg,
          })
        }

        return Promise.reject(response.data)
      }

      // 原有逻辑：status === 1 的 warning 提示（兼容旧接口）
      if (response.data.status === 1) {
        if (response.data.error) {
          if (!hideErrorDialog) {
            useFaToast().warning('Warning', {
              description: response.data.error,
            })
          }
          return Promise.reject(response.data)
        }
      }
      else if (response.data.status === 0) {
        useAppAccountStore().requestLogout()
      }

      return Promise.resolve(response.data)
    }
    else {
      return Promise.reject(response.data)
    }
  },
  async (error) => {
    const config = error.config
    if (!config || !config.retry) {
      return handleError(error)
    }
    config.retryCount = config.retryCount || 0
    if (config.retryCount >= MAX_RETRY_COUNT) {
      return handleError(error)
    }
    config.retryCount += 1
    await new Promise(resolve => setTimeout(resolve, RETRY_DELAY))
    return api(config)
  },
)

export default api

export async function downloadFile(url: string, fileName: string) {
  const appAccountStore = useAppAccountStore()
  const token = appAccountStore.token

  const baseURL = api.defaults.baseURL || ''
  const fullUrl = /^https?:\/\//i.test(url) ? url : `${baseURL.replace(/\/$/, '')}${url.startsWith('/') ? '' : '/'}${url}`

  const response = await fetch(fullUrl, {
    headers: {
      [tokenHeadName]: `Bearer ${token}`,
    },
  })

  if (!response.ok) {
    throw new Error(`下载失败: ${response.status}`)
  }

  const blob = await response.blob()
  const blobUrl = URL.createObjectURL(blob)

  const link = document.createElement('a')
  link.href = blobUrl
  link.download = fileName
  document.body.appendChild(link)
  link.click()
  document.body.removeChild(link)

  URL.revokeObjectURL(blobUrl)
}

export function getFileNameFromContentDisposition(contentDisposition: string): string {
  const match = contentDisposition.match(/filename[^;=\n]*=((['"]).*?\2|[^;\n]*)/)
  if (match && match[1]) {
    return match[1].replace(/['"]/g, '')
  }
  return 'download'
}