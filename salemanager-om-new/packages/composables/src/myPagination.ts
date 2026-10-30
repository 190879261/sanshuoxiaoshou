import { ref } from 'vue'

interface PageInfo {
  PageIndex: number
  PageSize: number
  OrderBy: string
}

export function useMyPagination(fetchFn: () => void | Promise<void>, defaultOrderBy = 'Id DESC') {
  const pageInfo = ref<PageInfo>({
    PageIndex: 1,
    PageSize: 20,
    OrderBy: defaultOrderBy,
  })
  const dataTotal = ref(0)

  function sizeChange(size: number) {
    pageInfo.value.PageIndex = 1
    pageInfo.value.PageSize = size
    fetchFn()
  }

  function currentChange(page = 1) {
    pageInfo.value.PageIndex = page
    fetchFn()
  }

  function sortChange(data: { column: any, prop: string | null, order: string | null }, columnMap?: Map<string, string>) {
    const { prop, order } = data
    const columnTir = columnMap?.get(prop as string) ?? prop
    const dir = order === 'ascending' ? 'ASC' : 'DESC'
    pageInfo.value.OrderBy = `${columnTir} ${dir}`
    pageInfo.value.PageIndex = 1
    fetchFn()
  }

  return {
    pageInfo,
    dataTotal,
    sizeChange,
    currentChange,
    sortChange,
  }
}
