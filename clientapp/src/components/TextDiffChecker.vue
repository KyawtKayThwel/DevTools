<template>
  <section class="text-diff-checker">
    <header class="tool-header">
      <h2>Text Diff Checker</h2>
      <p>Compare two text blocks in a Git-style side-by-side diff and resolve each change into one merged result.</p>
    </header>

    <div class="editors">
      <div class="panel">
        <div class="panel-head">Original Text</div>
        <textarea
          v-if="!showInlineResult || showEditorsDuringCompare"
          v-model="leftText"
          class="editor source-editor"
          placeholder="Paste original text..."
        ></textarea>
        <div v-if="showInlineResult && inlineRows.length" class="inline-panel-wrap">
          <div class="inline-panel">
            <template v-for="(row, idx) in inlineRows" :key="`left-${idx}`">
              <div
                class="inline-preview-line"
                :class="inlineRowClass(row, idx, 'left')"
                @click="handleInlineRowClick(idx, 'left')"
              >
                <span class="line-no-stack">
                  <span
                    v-for="(lineNumber, numberIndex) in getInlineLineNumbers(row, 'left')"
                    :key="`left-line-${idx}-${numberIndex}`"
                    class="line-no"
                  >
                    {{ lineNumber ?? ' ' }}
                  </span>
                </span>
                <span
                  class="inline-text"
                  :class="{
                    'inline-clickable': canInteractWithInlineRow(row),
                    'inline-text-placeholder': hasInlinePlaceholderLines(row, 'left')
                  }"
                  v-html="displayInlineHtml(row, 'left')"
                ></span>
                <button
                  v-if="shouldShowInlineMergeButton(row, idx, 'left')"
                  type="button"
                  class="mini ghost-mini"
                  @click.stop="mergeInlineRow(idx, 'left')"
                  :disabled="isInlineMergedTo(idx, 'left')"
                >
                  {{ isInlineMergedTo(idx, 'left') ? 'Merged' : 'Merge' }}
                </button>
              </div>
            </template>
          </div>
        </div>
      </div>

      <div class="panel">
        <div class="panel-head">Updated Text</div>
        <textarea
          v-if="!showInlineResult || showEditorsDuringCompare"
          v-model="rightText"
          class="editor source-editor"
          placeholder="Paste updated text..."
        ></textarea>
        <div v-if="showInlineResult && inlineRows.length" class="inline-panel-wrap">
          <div class="inline-panel">
            <template v-for="(row, idx) in inlineRows" :key="`right-${idx}`">
              <div
                class="inline-preview-line"
                :class="inlineRowClass(row, idx, 'right')"
                @click="handleInlineRowClick(idx, 'right')"
              >
                <span class="line-no-stack">
                  <span
                    v-for="(lineNumber, numberIndex) in getInlineLineNumbers(row, 'right')"
                    :key="`right-line-${idx}-${numberIndex}`"
                    class="line-no"
                  >
                    {{ lineNumber ?? ' ' }}
                  </span>
                </span>
                <span
                  class="inline-text"
                  :class="{
                    'inline-clickable': canInteractWithInlineRow(row),
                    'inline-text-placeholder': hasInlinePlaceholderLines(row, 'right')
                  }"
                  v-html="displayInlineHtml(row, 'right')"
                ></span>
                <button
                  v-if="shouldShowInlineMergeButton(row, idx, 'right')"
                  type="button"
                  class="mini ghost-mini"
                  @click.stop="mergeInlineRow(idx, 'right')"
                  :disabled="isInlineMergedTo(idx, 'right')"
                >
                  {{ isInlineMergedTo(idx, 'right') ? 'Merged' : 'Merge' }}
                </button>
              </div>
            </template>
          </div>
        </div>
      </div>
    </div>

    <div class="action-row">
      <button type="button" @click="compareText">Compare</button>
      <button type="button" class="ghost" @click="clearAll">Clear</button>
    </div>

    <p v-if="error" class="error">{{ error }}</p>

    <div class="merged-panel">
      <div class="panel-head split">
        <span>Merged Result</span>
        <div class="merge-actions">
          <button type="button" @click="copyMerged" :disabled="!hasMergedLines">Copy</button>
          <button type="button" @click="saveMerged" :disabled="!hasMergedLines || saving">
            {{ saving ? 'Saving...' : 'Save' }}
          </button>
        </div>
      </div>
      <div class="merged-split">
        <div>
          <div class="panel-head merged-subhead">Original Result</div>
          <textarea class="editor merged" readonly :value="mergedOriginalText"></textarea>
        </div>
        <div>
          <div class="panel-head merged-subhead">Updated Result</div>
          <textarea class="editor merged" readonly :value="mergedUpdatedText"></textarea>
        </div>
      </div>
    </div>

    <p v-if="saveMessage" class="save-message">{{ saveMessage }}</p>
  </section>
</template>

<script setup lang="ts">
import { computed, nextTick, ref, watch } from 'vue'
import { authState } from '../services/auth'
import { saveResult } from '../services/savedResults'

type MergeRow = {
  index: number
  a: string
  b: string
  leftExists: boolean
  rightExists: boolean
  leftLine: number | null
  rightLine: number | null
  isDifferent: boolean
  operation: 'equal' | 'replace' | 'insert' | 'delete'
  selected: 'A' | 'B' | 'same'
}

type InlineDiffRow = {
  mergeRowIndex: number
  type: 'changed' | 'added' | 'removed' | 'unchanged'
  rowIndexes: number[]
  leftLineNumbers: Array<number | null>
  rightLineNumbers: Array<number | null>
  leftPlaceholderLines: boolean[]
  rightPlaceholderLines: boolean[]
  leftHtml: string
  rightHtml: string
  leftRaw: string
  rightRaw: string
  leftLine: number | null
  rightLine: number | null
}

const leftText = ref('Line A\nLine B\nLine C')
const rightText = ref('Line A\nLine B updated\nLine C\nLine D')

const mergeRows = ref<MergeRow[]>([])
const mergedText = ref('')
const error = ref('')
const saveMessage = ref('')
const saving = ref(false)
const showInlineResult = ref(false)
const showEditorsDuringCompare = ref(false)
const selectedInlineKey = ref('')
const suppressInputReset = ref(false)
const lastComparedLeft = ref(leftText.value)
const lastComparedRight = ref(rightText.value)

const hasInput = computed(() => leftText.value.trim() !== '' || rightText.value.trim() !== '')
const hasMergedLines = computed(() => mergedText.value !== '' || mergeRows.value.length > 0)
const mergedOriginalText = computed(() =>
  mergeRows.value.filter((row) => row.leftExists).map((row) => row.a).join('\n')
)
const mergedUpdatedText = computed(() =>
  mergeRows.value.filter((row) => row.rightExists).map((row) => row.b).join('\n')
)

const compareText = () => {
  error.value = ''

  if (!hasInput.value) {
    clearAll()
    return
  }

  lastComparedLeft.value = leftText.value
  lastComparedRight.value = rightText.value
  buildMergeRows()
  updateMergedResult()
  showInlineResult.value = mergeRows.value.length > 0
  showEditorsDuringCompare.value = false
  selectedInlineKey.value = ''
}

const clearAll = () => {
  leftText.value = ''
  rightText.value = ''
  mergeRows.value = []
  mergedText.value = ''
  error.value = ''
  showInlineResult.value = false
  showEditorsDuringCompare.value = false
  selectedInlineKey.value = ''
}

const copyMerged = async () => {
  if (!hasMergedLines.value) return
  await navigator.clipboard.writeText(mergedText.value)
}

const saveMerged = async () => {
  if (!hasMergedLines.value) {
    saveMessage.value = 'Nothing to save yet.'
    return
  }

  if (!authState.token) {
    saveMessage.value = 'Please login or register to save results.'
    return
  }

  saving.value = true
  saveMessage.value = ''

  try {
    await saveResult({
      toolType: 'text-diff',
      title: 'Merged Diff Result',
      input: `LEFT:\n${leftText.value}\n\nRIGHT:\n${rightText.value}`,
      output: mergedText.value
    })
    saveMessage.value = 'Saved successfully.'
  } catch (err: any) {
    saveMessage.value = err.message || 'Failed to save result.'
  } finally {
    saving.value = false
  }
}

const onInputChanged = () => {
  mergeRows.value = []
  mergedText.value = ''
  showInlineResult.value = false
  showEditorsDuringCompare.value = false
  error.value = ''
  selectedInlineKey.value = ''
}

watch([leftText, rightText], () => {
  if (suppressInputReset.value) {
    return
  }

  if (showInlineResult.value) {
    compareText()
    return
  }

  onInputChanged()
})

const buildMergeRows = () => {
  const aLines = leftText.value.replace(/\r\n/g, '\n').split('\n')
  const bLines = rightText.value.replace(/\r\n/g, '\n').split('\n')
  const leftCount = aLines.length
  const rightCount = bLines.length
  const costs: number[][] = Array.from({ length: leftCount + 1 }, () =>
    Array.from({ length: rightCount + 1 }, () => 0)
  )

  for (let leftIndex = leftCount - 1; leftIndex >= 0; leftIndex -= 1) {
    costs[leftIndex]![rightCount] = (costs[leftIndex + 1]?.[rightCount] ?? 0) + GAP_COST
  }

  for (let rightIndex = rightCount - 1; rightIndex >= 0; rightIndex -= 1) {
    costs[leftCount]![rightIndex] = (costs[leftCount]?.[rightIndex + 1] ?? 0) + GAP_COST
  }

  for (let leftIndex = leftCount - 1; leftIndex >= 0; leftIndex -= 1) {
    for (let rightIndex = rightCount - 1; rightIndex >= 0; rightIndex -= 1) {
      const leftLine = aLines[leftIndex] ?? ''
      const rightLine = bLines[rightIndex] ?? ''
      const replaceCost =
        getLineSubstitutionCost(leftLine, rightLine) + (costs[leftIndex + 1]?.[rightIndex + 1] ?? 0)
      const deleteCost = GAP_COST + (costs[leftIndex + 1]?.[rightIndex] ?? 0)
      const insertCost = GAP_COST + (costs[leftIndex]?.[rightIndex + 1] ?? 0)

      costs[leftIndex]![rightIndex] = Math.min(replaceCost, deleteCost, insertCost)
    }
  }

  const rows: MergeRow[] = []
  let leftIndex = 0
  let rightIndex = 0
  let rowIndex = 0

  while (leftIndex < leftCount || rightIndex < rightCount) {
    const leftLine = aLines[leftIndex] ?? ''
    const rightLine = bLines[rightIndex] ?? ''

    if (leftIndex < leftCount && rightIndex < rightCount) {
      const replaceCost =
        getLineSubstitutionCost(leftLine, rightLine) + (costs[leftIndex + 1]?.[rightIndex + 1] ?? 0)

      if (replaceCost <= (costs[leftIndex]?.[rightIndex] ?? Number.POSITIVE_INFINITY) + 1e-9) {
        const isDifferent = leftLine !== rightLine
        rows.push({
          index: rowIndex,
          a: leftLine,
          b: rightLine,
          leftExists: true,
          rightExists: true,
          leftLine: leftIndex + 1,
          rightLine: rightIndex + 1,
          isDifferent,
          operation: isDifferent ? 'replace' : 'equal',
          selected: isDifferent ? 'B' : 'same'
        })
        leftIndex += 1
        rightIndex += 1
        rowIndex += 1
        continue
      }
    }

    const deleteCost =
      leftIndex < leftCount
        ? GAP_COST + (costs[leftIndex + 1]?.[rightIndex] ?? Number.POSITIVE_INFINITY)
        : Number.POSITIVE_INFINITY
    const insertCost =
      rightIndex < rightCount
        ? GAP_COST + (costs[leftIndex]?.[rightIndex + 1] ?? Number.POSITIVE_INFINITY)
        : Number.POSITIVE_INFINITY

    if (deleteCost <= insertCost) {
      rows.push({
        index: rowIndex,
        a: leftLine,
        b: '',
        leftExists: true,
        rightExists: false,
        leftLine: leftIndex + 1,
        rightLine: null,
        isDifferent: true,
        operation: 'delete',
        selected: 'B'
      })
      leftIndex += 1
      rowIndex += 1
      continue
    }

    rows.push({
      index: rowIndex,
      a: '',
      b: rightLine,
      leftExists: false,
      rightExists: true,
      leftLine: null,
      rightLine: rightIndex + 1,
      isDifferent: true,
      operation: 'insert',
      selected: 'B'
    })
    rightIndex += 1
    rowIndex += 1
  }

  mergeRows.value = rows
}

const updateMergedResult = () => {
  mergedText.value = mergeRows.value
    .map((row) => {
      if (row.selected === 'A') {
        return row.leftExists ? row.a : null
      }

      if (row.selected === 'B') {
        return row.rightExists ? row.b : null
      }

      return row.leftExists ? row.a : row.rightExists ? row.b : null
    })
    .filter((row): row is string => row !== null)
    .join('\n')
}

const syncInputsFromRows = () => {
  suppressInputReset.value = true
  leftText.value = mergeRows.value.filter((row) => row.leftExists).map((row) => row.a).join('\n')
  rightText.value = mergeRows.value.filter((row) => row.rightExists).map((row) => row.b).join('\n')
  void nextTick(() => {
    suppressInputReset.value = false
  })
}

const displayLineValue = (value: string | null) => {
  return value === null ? ' ' : value
}

const escapeHtml = (value: string) => {
  return String(value)
    .replace(/&/g, '&amp;')
    .replace(/</g, '&lt;')
    .replace(/>/g, '&gt;')
    .replace(/\"/g, '&quot;')
    .replace(/'/g, '&#39;')
}

const EMPTY_LINE_HTML = '<span class="inline-empty-line">&nbsp;</span>'
const GAP_COST = 1
const MIN_SUBSTITUTION_SIMILARITY = 0.3
const UNRELATED_SUBSTITUTION_COST = 2.1

const tokenize = (value: string) => {
  const tokens = value.match(/\s+|[^\s]+/g)
  return tokens ?? []
}

const getCharacterSimilarity = (left: string, right: string) => {
  const normalizedLeft = left.replace(/\s+/g, ' ').trim().toLowerCase()
  const normalizedRight = right.replace(/\s+/g, ' ').trim().toLowerCase()

  if (!normalizedLeft && !normalizedRight) {
    return 1
  }

  if (!normalizedLeft || !normalizedRight) {
    return 0
  }

  const leftLength = normalizedLeft.length
  const rightLength = normalizedRight.length
  const lcs: number[][] = Array.from({ length: leftLength + 1 }, () =>
    Array.from({ length: rightLength + 1 }, () => 0)
  )

  for (let leftIndex = leftLength - 1; leftIndex >= 0; leftIndex -= 1) {
    for (let rightIndex = rightLength - 1; rightIndex >= 0; rightIndex -= 1) {
      if (normalizedLeft[leftIndex] === normalizedRight[rightIndex]) {
        lcs[leftIndex]![rightIndex] = (lcs[leftIndex + 1]?.[rightIndex + 1] ?? 0) + 1
      } else {
        lcs[leftIndex]![rightIndex] = Math.max(
          lcs[leftIndex + 1]?.[rightIndex] ?? 0,
          lcs[leftIndex]?.[rightIndex + 1] ?? 0
        )
      }
    }
  }

  return (lcs[0]?.[0] ?? 0) / Math.max(leftLength, rightLength)
}

const getLineSubstitutionCost = (left: string, right: string) => {
  if (left === right) {
    return 0
  }

  const similarity = getCharacterSimilarity(left, right)
  if (similarity < MIN_SUBSTITUTION_SIMILARITY) {
    return UNRELATED_SUBSTITUTION_COST
  }

  return 1 - similarity
}

const getChangedTokenIndexes = (tokensA: string[], tokensB: string[]) => {
  const m = tokensA.length
  const n = tokensB.length
  const lcs: number[][] = Array.from({ length: m + 1 }, () => Array.from({ length: n + 1 }, () => 0))

  for (let i = m - 1; i >= 0; i -= 1) {
    for (let j = n - 1; j >= 0; j -= 1) {
      const currentRow = lcs[i]
      const nextRow = lcs[i + 1]
      if (!currentRow || !nextRow) {
        continue
      }

      if (tokensA[i] === tokensB[j]) {
        currentRow[j] = (nextRow[j + 1] ?? 0) + 1
      } else {
        currentRow[j] = Math.max(nextRow[j] ?? 0, currentRow[j + 1] ?? 0)
      }
    }
  }

  const unchanged = new Set<number>()
  let leftIndex = 0
  let rightIndex = 0

  while (leftIndex < m && rightIndex < n) {
    if (tokensA[leftIndex] === tokensB[rightIndex]) {
      unchanged.add(leftIndex)
      leftIndex += 1
      rightIndex += 1
      continue
    }

    const nextLeft = lcs[leftIndex + 1]?.[rightIndex] ?? 0
    const nextRight = lcs[leftIndex]?.[rightIndex + 1] ?? 0

    if (nextLeft >= nextRight) {
      leftIndex += 1
      continue
    }

    rightIndex += 1
  }

  const changed = new Set<number>()
  for (let index = 0; index < m; index += 1) {
    if (!unchanged.has(index)) {
      changed.add(index)
    }
  }

  return changed
}

const getInlineRowType = (rows: MergeRow[]): InlineDiffRow['type'] => {
  const allAdded = rows.every((row) => !row.leftExists && row.rightExists)
  if (allAdded) {
    return 'added'
  }

  const allRemoved = rows.every((row) => row.leftExists && !row.rightExists)
  if (allRemoved) {
    return 'removed'
  }

  return rows.every((row) => !row.isDifferent) ? 'unchanged' : 'changed'
}

const isAttachableTrailingLineChange = (row: MergeRow) => {
  if (!row.isDifferent) {
    return false
  }

  if (row.leftExists && !row.rightExists) {
    return true
  }

  if (!row.leftExists && row.rightExists) {
    return true
  }

  return false
}

const appendMergeRowToInlineRow = (target: InlineDiffRow, row: MergeRow, rowIndex: number) => {
  target.type = 'changed'
  target.mergeRowIndex = rowIndex
  target.rowIndexes.push(rowIndex)
  target.leftLineNumbers.push(row.leftExists ? row.leftLine : null)
  target.rightLineNumbers.push(row.rightExists ? row.rightLine : null)
  target.leftPlaceholderLines.push(!row.leftExists && row.rightExists)
  target.rightPlaceholderLines.push(!row.rightExists && row.leftExists)
  target.leftHtml = `${target.leftHtml}\n${getLineDiffHtml(row.a, row.b, row.isDifferent, 'left')}`
  target.rightHtml = `${target.rightHtml}\n${getLineDiffHtml(row.b, row.a, row.isDifferent, 'right')}`
  target.leftRaw = `${target.leftRaw}\n${row.a}`
  target.rightRaw = `${target.rightRaw}\n${row.b}`
}

const canAttachTrailingLineToPreviousInlineRow = (previousInlineRow: InlineDiffRow | undefined, row: MergeRow) => {
  if (!previousInlineRow) {
    return false
  }

  if (!isAttachableTrailingLineChange(row)) {
    return false
  }

  return !isInlinePlaceholder(previousInlineRow, 'left') && !isInlinePlaceholder(previousInlineRow, 'right')
}

const buildChangedBlocks = (rows: MergeRow[]) => {
  const groupedRows: MergeRow[][] = []
  const pendingLeadingRows: MergeRow[] = []

  rows.forEach((row) => {
    if (row.operation === 'replace') {
      groupedRows.push([row])
      return
    }

    if (!groupedRows.length) {
      pendingLeadingRows.push(row)
      return
    }

    groupedRows[groupedRows.length - 1]?.push(row)
  })

  if (!groupedRows.length) {
    return rows.length ? [rows] : []
  }

  if (pendingLeadingRows.length) {
    groupedRows[0]?.unshift(...pendingLeadingRows)
  }

  return groupedRows
}

const inlineRows = computed<InlineDiffRow[]>(() => {
  const rows: InlineDiffRow[] = []

  for (let index = 0; index < mergeRows.value.length; index += 1) {
    const current = mergeRows.value[index]
    if (!current) {
      continue
    }

    if (!current.isDifferent) {
      rows.push({
        mergeRowIndex: index,
        type: 'unchanged',
        rowIndexes: [index],
        leftLineNumbers: [current.leftExists ? current.leftLine : null],
        rightLineNumbers: [current.rightExists ? current.rightLine : null],
        leftPlaceholderLines: [false],
        rightPlaceholderLines: [false],
        leftHtml: getLineDiffHtml(current.a, current.b, false, 'left'),
        rightHtml: getLineDiffHtml(current.b, current.a, false, 'right'),
        leftRaw: current.a,
        rightRaw: current.b,
        leftLine: current.leftLine,
        rightLine: current.rightLine
      })
      continue
    }

    const changedRun: MergeRow[] = [current]
    const changedIndexes = [index]

    while (mergeRows.value[index + 1]?.isDifferent) {
      index += 1
      const next = mergeRows.value[index]
      if (!next) {
        break
      }

      changedRun.push(next)
      changedIndexes.push(index)
    }

    const blocks = buildChangedBlocks(changedRun)
    let blockStartIndex = 0

    blocks.forEach((block) => {
      const rowIndexes = changedIndexes.slice(blockStartIndex, blockStartIndex + block.length)
      blockStartIndex += block.length

      block.forEach((row, blockRowOffset) => {
        const previousInlineRow = rows[rows.length - 1]
        const mergeRowIndex = rowIndexes[blockRowOffset] ?? rowIndexes[0] ?? index

        if (previousInlineRow && canAttachTrailingLineToPreviousInlineRow(previousInlineRow, row)) {
          appendMergeRowToInlineRow(previousInlineRow, row, mergeRowIndex)
          return
        }

        rows.push({
          mergeRowIndex,
          type: getInlineRowType([row]),
          rowIndexes: [mergeRowIndex],
          leftLineNumbers: [row.leftExists ? row.leftLine : null],
          rightLineNumbers: [row.rightExists ? row.rightLine : null],
          leftPlaceholderLines: [!row.leftExists && row.rightExists],
          rightPlaceholderLines: [!row.rightExists && row.leftExists],
          leftHtml: getLineDiffHtml(row.a, row.b, row.isDifferent, 'left'),
          rightHtml: getLineDiffHtml(row.b, row.a, row.isDifferent, 'right'),
          leftRaw: row.a,
          rightRaw: row.b,
          leftLine: row.leftLine,
          rightLine: row.rightLine
        })
      })
    })
  }

  return rows
})

const inlineMergeKey = (index: number, side: 'left' | 'right') => `${side}-${index}`

const isInlineMergedTo = (index: number, side: 'left' | 'right') => {
  const inlineRow = inlineRows.value[index]
  if (!inlineRow) {
    return false
  }

  return inlineRow.rowIndexes.every((rowIndex) => {
    const row = mergeRows.value[rowIndex]
    return !!row && !row.isDifferent && row.selected === (side === 'left' ? 'A' : 'B')
  })
}

const selectInlineRow = (index: number, side: 'left' | 'right') => {
  selectedInlineKey.value = inlineMergeKey(index, side)
}

const handleInlineRowClick = (index: number, side: 'left' | 'right') => {
  const row = inlineRows.value[index]
  if (!row || !canInteractWithInlineRow(row)) {
    return
  }

  selectInlineRow(index, side)
}

const isInlineRowSelected = (index: number, side?: 'left' | 'right') => {
  if (side) {
    return selectedInlineKey.value === inlineMergeKey(index, side)
  }

  return selectedInlineKey.value.endsWith(`-${index}`)
}

const displayInlineHtml = (row: InlineDiffRow, side: 'left' | 'right') => {
  const html = side === 'left' ? row.leftHtml : row.rightHtml
  const placeholderLines = getInlinePlaceholderLines(row, side)

  if (html && html !== ' ') {
    return addInlineLineMarkup(html, placeholderLines, row.type, side)
  }

  return addInlineLineMarkup(EMPTY_LINE_HTML, placeholderLines, row.type, side)
}

const getInlineLineNumbers = (row: InlineDiffRow, side: 'left' | 'right') => {
  return side === 'left' ? row.leftLineNumbers : row.rightLineNumbers
}

const getInlinePlaceholderLines = (row: InlineDiffRow, side: 'left' | 'right') => {
  return side === 'left' ? row.leftPlaceholderLines : row.rightPlaceholderLines
}

const addInlineLineMarkup = (
  html: string,
  placeholderLines: boolean[],
  rowType: InlineDiffRow['type'],
  side: 'left' | 'right'
) => {
  return html
    .split('\n')
    .map((lineHtml, index) => {
      let className = 'inline-render-line'

      if (placeholderLines[index]) {
        className += ' inline-placeholder-line'
      } else if (rowType === 'added' || (rowType === 'changed' && side === 'right')) {
        className += ' inline-added-line-block'
      } else if (rowType === 'removed' || (rowType === 'changed' && side === 'left')) {
        className += ' inline-removed-line-block'
      }

      return `<span class="${className}">${lineHtml}</span>`
    })
    .join('\n')
}
const isInlinePlaceholder = (row: InlineDiffRow, side: 'left' | 'right') => {
  const placeholderLines = getInlinePlaceholderLines(row, side)
  return placeholderLines.length > 0 && placeholderLines.every(Boolean)
}

const canMergeInlineRow = (row: InlineDiffRow) => {
  return (
    row.leftRaw !== row.rightRaw ||
    row.leftPlaceholderLines.some(Boolean) ||
    row.rightPlaceholderLines.some(Boolean)
  )
}

const hasInlinePlaceholderLines = (row: InlineDiffRow, side: 'left' | 'right') => {
  return getInlinePlaceholderLines(row, side).some(Boolean)
}

const canInteractWithInlineRow = (row: InlineDiffRow) => {
  return canMergeInlineRow(row)
}

const shouldShowInlineMergeButton = (row: InlineDiffRow, index: number, side: 'left' | 'right') => {
  if (!canInteractWithInlineRow(row)) {
    return false
  }

  return isInlineRowSelected(index, side)
}

const inlineRowClass = (row: InlineDiffRow, index: number, side: 'left' | 'right') => {
  const classList = [`row-${row.type}`]

  if (row.type === 'changed') {
    classList.push(side === 'left' ? 'row-changed-left' : 'row-changed-right')
  }

  if (isInlinePlaceholder(row, side)) {
    classList.push('row-placeholder')
  }

  if (hasInlinePlaceholderLines(row, side)) {
    classList.push('row-line-styled')
  }

  if (isInlineRowSelected(index, side) && canInteractWithInlineRow(row)) {
    classList.push('row-active')
  }

  if (isInlineMergedTo(index, side) && !isInlinePlaceholder(row, side)) {
    classList.push('row-selected')
  }

  return classList
}

const getLineDiffHtml = (value: string, otherValue: string, isDifferent: boolean, side: 'left' | 'right') => {
  const safeValue = displayLineValue(value)
  if (!isDifferent) {
    return safeValue ? escapeHtml(safeValue) : EMPTY_LINE_HTML
  }

  const tokens = tokenize(safeValue)
  const otherTokens = tokenize(displayLineValue(otherValue))
  const changedIndexes = getChangedTokenIndexes(tokens, otherTokens)

  if (!tokens.length) {
    return ' '
  }

  return tokens
    .map((token, index) => {
      const escaped = escapeHtml(token)
      return changedIndexes.has(index)
        ? `<span class="${side === 'right' ? 'inline-added-char' : 'inline-removed-char'}">${escaped}</span>`
        : escaped
    })
    .join('')
}

const chooseLine = (rowIndexes: number[], source: 'left' | 'right') => {
  rowIndexes.forEach((rowIndex) => {
    const row = mergeRows.value[rowIndex]
    if (!row || !row.isDifferent) {
      return
    }

    if (source === 'left') {
      row.b = row.leftExists ? row.a : ''
      row.rightExists = row.leftExists
      row.selected = 'A'
    } else {
      row.a = row.rightExists ? row.b : ''
      row.leftExists = row.rightExists
      row.selected = 'B'
    }

    row.operation = 'equal'
    row.isDifferent = false
  })

  updateMergedResult()
  syncInputsFromRows()
}

const mergeInlineRow = (index: number, side: 'left' | 'right') => {
  const inlineRow = inlineRows.value[index]
  if (!inlineRow) {
    return
  }

  chooseLine(inlineRow.rowIndexes, side)
}
</script>

<style scoped>
.text-diff-checker {
  width: 80vw;
  min-height: 60vh;
  margin: 24px auto 40px;
  padding: 20px;
  background: linear-gradient(145deg, #e0f2fe 0%, #f0fdfa 48%, #dcfce7 100%);
}

.tool-header {
  text-align: center;
  margin-bottom: 18px;
}

.tool-header h2 {
  margin: 0;
  color: #0f766e;
  font-size: 2rem;
}

.tool-header p {
  margin-top: 6px;
  color: #334155;
}

.editors {
  display: grid;
  grid-template-columns: 1fr 1fr;
  gap: 16px;
}

.panel,
.merged-panel {
  background: #fff;
  border: 1px solid #cbd5e1;
}

.panel-head {
  padding: 10px 14px;
  border-bottom: 1px solid #cbd5e1;
  font-weight: 600;
  color: #115e59;
  background: #ecfeff;
}

.panel-head.split {
  display: flex;
  justify-content: space-between;
  align-items: center;
}

.merge-actions {
  display: flex;
  gap: 8px;
}

.editor {
  width: 100%;
  min-height: 240px;
  border: none;
  outline: none;
  resize: vertical;
  padding: 14px;
  font-family: Consolas, Monaco, monospace;
  font-size: 14px;
  line-height: 1.5;
  color: #0f172a;
  box-sizing: border-box;
}

.editor.merged {
  min-height: 180px;
}

.merged-split {
  display: grid;
  grid-template-columns: 1fr 1fr;
  gap: 16px;
}

.merged-subhead {
  border-top: 1px solid #cbd5e1;
}

.source-editor {
  min-height: 250px;
}

.action-row {
  display: flex;
  flex-wrap: wrap;
  gap: 10px;
  margin: 14px 0;
}

.action-row button {
  border: none;
  border-radius: 8px;
  background: #0d9488;
  color: #fff;
  padding: 8px 12px;
  cursor: pointer;
}

.action-row button:hover {
  background: #0f766e;
}

.action-row button.ghost {
  background: #64748b;
}

.action-row button.ghost:hover {
  background: #475569;
}

.error {
  color: #b91c1c;
  margin: 8px 0;
}

.summary {
  display: flex;
  gap: 16px;
  margin-bottom: 10px;
  color: #0f172a;
  font-weight: 600;
}

.merge-status {
  display: flex;
  gap: 16px;
  margin-bottom: 10px;
  color: #0f172a;
  font-weight: 600;
}

.inline-panel-wrap {
  border-top: 1px solid #cbd5e1;
  background: #f8fafc;
}

.inline-panel {
  min-height: 350px;
  overflow: visible;
  padding: 10px 14px;
  font-family: Consolas, Monaco, monospace;
  font-size: 13px;
  white-space: pre-wrap;
  word-break: break-word;
  color: #0f172a;
}

.inline-preview-line {
  display: flex;
  align-items: flex-start;
  gap: 8px;
  min-height: 1.4rem;
  margin-bottom: 6px;
  padding: 4px 6px;
  border: none;
  border-radius: 8px;
}

.line-no-stack {
  display: flex;
  flex-direction: column;
  min-width: 2.2rem;
}

.line-no {
  display: inline-block;
  min-width: 2.2rem;
  min-height: 1.4rem;
  color: #64748b;
  font-weight: 700;
}

.inline-text {
  flex: 1;
  white-space: pre-wrap;
  display: block;
}

.inline-clickable {
  cursor: pointer;
}

.inline-clickable:hover {
  background: #eef2ff;
}

.inline-preview-line.row-unchanged {
  background: #f8fafc;
}

.inline-preview-line.row-changed.row-changed-left {
  background: #fef2f2;
}

.inline-preview-line.row-changed.row-changed-right {
  background: #f0fdf4;
}

.inline-preview-line.row-added {
  background: #f0fdf4;
}

.inline-preview-line.row-removed {
  background: #fef2f2;
}

.inline-preview-line.row-placeholder {
  background: repeating-linear-gradient(
    -45deg,
    #e5e7eb 0,
    #e5e7eb 8px,
    #f3f4f6 8px,
    #f3f4f6 16px
  );
  border-color: transparent;
}

.inline-preview-line.row-line-styled,
.inline-preview-line.row-line-styled.row-changed.row-changed-left,
.inline-preview-line.row-line-styled.row-changed.row-changed-right,
.inline-preview-line.row-line-styled.row-added,
.inline-preview-line.row-line-styled.row-removed,
.inline-preview-line.row-line-styled.row-placeholder {
  background: transparent;
}

.inline-preview-line.row-placeholder.row-active,
.inline-preview-line.row-placeholder.row-selected {
  box-shadow: none;
}

.inline-preview-line.row-selected,
.inline-preview-line.row-active {
  box-shadow: none;
}

.inline-text :deep(.inline-added-line) {
  display: inline-block;
  width: 100%;
  background: #dcfce7;
  color: #166534;
}

.inline-text :deep(.inline-removed-line) {
  display: inline-block;
  width: 100%;
  background: #fee2e2;
  color: #b91c1c;
}

.inline-text :deep(.inline-added-char) {
  background: #bbf7d0;
  color: #166534;
  font-weight: 700;
}

.inline-text :deep(.inline-removed-char) {
  background: #fecaca;
  color: #b91c1c;
  font-weight: 700;
}

.inline-text :deep(.inline-empty-line) {
  display: inline-block;
  width: 100%;
  min-height: 1.4rem;
}

.inline-text :deep(.inline-render-line) {
  display: block;
  width: 100%;
  border-radius: 4px;
}

.inline-text :deep(.inline-added-line-block) {
  background: #f0fdf4;
}

.inline-text :deep(.inline-removed-line-block) {
  background: #fef2f2;
}

.inline-text :deep(.inline-placeholder-line) {
  background: repeating-linear-gradient(
    -45deg,
    #e5e7eb 0,
    #e5e7eb 8px,
    #f8fafc 8px,
    #f8fafc 16px
  );
}

.inline-text-placeholder {
  color: #6b7280;
}

.inline-text-placeholder :deep(.inline-empty-line) {
  background: repeating-linear-gradient(
    -45deg,
    #e5e7eb 0,
    #e5e7eb 8px,
    #f8fafc 8px,
    #f8fafc 16px
  );
  border-radius: 4px;
}

.inline-text :deep(.inline-placeholder-line .inline-added-char),
.inline-text :deep(.inline-placeholder-line .inline-removed-char) {
  background: transparent;
  color: #6b7280;
}

.mini {
  border: none;
  border-radius: 6px;
  background: #0d9488;
  color: #fff;
  padding: 4px 8px;
  font-size: 12px;
  cursor: pointer;
}

.mini:hover {
  background: #0f766e;
}

.mini-added {
  background: #15803d;
}

.mini-added:hover {
  background: #166534;
}

.mini-removed {
  background: #be123c;
}

.mini-removed:hover {
  background: #9f1239;
}

.mini-same {
  background: #0d9488;
}

.mini:disabled {
  background: #94a3b8;
  cursor: not-allowed;
}

.ghost-mini {
  background: #64748b;
}

.ghost-mini:hover {
  background: #475569;
}

.save-message {
  color: #0f766e;
  margin-top: 10px;
  font-weight: 600;
}

@media (max-width: 900px) {
  .text-diff-checker {
    width: 92vw;
  }

  .editors {
    grid-template-columns: 1fr;
  }

  .merged-split {
    grid-template-columns: 1fr;
  }
}
</style>
