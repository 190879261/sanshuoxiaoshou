<script setup lang="ts">
// 行政区划数据来源于 https://github.com/modood/Administrative-divisions-of-China
import pcasRaw from './pcas-code.json'

defineOptions({
  name: 'PcasCascader',
})

const props = withDefaults(
  defineProps<{
    disabled?: boolean
    type?: 'pc' | 'pca' | 'pcas'
    format?: 'code' | 'name' | 'both'
  }>(),
  {
    disabled: false,
    type: 'pca',
    format: 'code',
  },
)

type ValueType = string[] | { code: string, name: string }[]

const value = defineModel<ValueType>({
  default: () => [],
})

interface pcasItem {
  code: string
  name: string
  children?: pcasItem[]
}

const pcasData = computed(() => {
  const data: pcasItem[] = []
  // 省份
  pcasRaw.forEach((p: any) => {
    const tempP: pcasItem = {
      code: p.code,
      name: p.name,
    }
    const tempChildrenC: pcasItem[] = []
    // 城市
    p.children.forEach((c: any) => {
      const tempC: pcasItem = {
        code: c.code,
        name: c.name,
      }
      if (['pca', 'pcas'].includes(props.type)) {
        const tempChildrenA: pcasItem[] = []
        // 区县
        c.children.forEach((a: any) => {
          const tempA: pcasItem = {
            code: a.code,
            name: a.name,
          }
          if (props.type === 'pcas') {
            const tempChildrenS: pcasItem[] = []
            // 街道
            a.children.forEach((s: any) => {
              const tempS: pcasItem = {
                code: s.code,
                name: s.name,
              }
              tempChildrenS.push(tempS)
            })
            tempA.children = tempChildrenS
          }
          tempChildrenA.push(tempA)
        })
        tempC.children = tempChildrenA
      }
      tempChildrenC.push(tempC)
    })
    tempP.children = tempChildrenC
    data.push(tempP)
  })
  return data
})

const myValue = computed({
  get: (): string[] => {
    return anyToCode(value.value)
  },
  set: (val: string[] | undefined) => {
    value.value = val ? codeToAny(val) : []
  },
})

function anyToCode(value: ValueType, dictionarie: any[] = pcasData.value): string[] {
  const input: string[] = []
  if (value.length > 0) {
    const firstItem = value[0]

    let findItem: any

    // 判断 value 是字符串数组还是对象数组
    if (typeof firstItem === 'string') {
      // 字符串数组
      findItem = dictionarie.find((item: any) => {
        if (props.format === 'code') {
          return item.code === firstItem
        }
        else if (props.format === 'name') {
          return item.name === firstItem
        }
        return false
      })
    }
    else {
      // 对象数组
      findItem = dictionarie.find((item: any) => {
        if (props.format === 'both') {
          return item.name === firstItem.name && item.code === firstItem.code
        }
        if (props.format === 'code') {
          return item.code === firstItem.code
        }
        else if (props.format === 'name') {
          return item.name === firstItem.name
        }
        return false
      })
    }

    if (findItem) {
      input.push(findItem.code)
      if (findItem.children && value.length > 1) {
        const rest = value.slice(1) as any
        input.push(...anyToCode(rest, findItem.children))
      }
    }
  }
  return input
}

function codeToAny(codes: string[], dictionarie: any[] = pcasData.value): any[] {
  const output: any[] = []
  const findItem = dictionarie.find((item: any) => item.code === codes[0])
  if (findItem) {
    switch (props.format) {
      case 'code':
        output.push(findItem.code)
        break
      case 'name':
        output.push(findItem.name)
        break
      case 'both':
        output.push({
          code: findItem.code,
          name: findItem.name,
        })
        break
    }
    const newCodes = codes.slice(1)
    if (newCodes.length > 0 && findItem.children) {
      output.push(...codeToAny(newCodes, findItem.children))
    }
  }
  return output
}
</script>

<template>
  <ElCascader v-model="myValue" :options="pcasData as any[]" :props="{ value: 'code', label: 'name' }" :disabled="disabled" clearable filterable />
</template>
