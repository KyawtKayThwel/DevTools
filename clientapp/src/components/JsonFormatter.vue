<template>
  <div class="json-formatter bg-gradient-to-br from-blue-100 via-white to-blue-200 rounded-xl shadow-lg p-6">
    <div class="header">
      <h1 style="color:#2563eb;font-weight:bold;font-size:2.2rem;">JSON Formatter & Validator</h1>
      <p style="color:#374151;font-size:1.1rem;">Paste your JSON below to format and validate</p>
    </div>


    <div class="editor-container">
      <div class="editor-panel">
        <div class="panel-header">
          <span style="color:#2563eb;font-weight:600;">Input JSON</span>
          <button @click="clearAll" class="btn-clear bg-red-500 hover:bg-red-600 text-white px-3 py-1 rounded shadow">Clear</button>
        </div>
        <textarea
          v-model="input"
          class="json-input border border-blue-300 rounded-lg p-2 text-gray-800 bg-white focus:border-blue-500 focus:ring-2 focus:ring-blue-200"
          :class="{ 'input-error': !!error || !!autoFixTokens }"
          placeholder="Paste your JSON here..."
          @input="onInputChange"
          style="min-height:120px;font-size:1rem;"
        ></textarea>
      </div>

      <div class="editor-panel">
        <div class="panel-header">
          <span style="color:#2563eb;font-weight:600;">Output</span>
          <button v-if="output" @click="copyOutput" class="btn-copy bg-green-500 hover:bg-green-600 text-white px-3 py-1 rounded shadow">Copy</button>
        </div>
        <div
          class="output-area border border-green-300 rounded-lg p-2 bg-white mt-2"
          :class="{ 'has-error': error }"
        >
          <pre v-if="displayOutputHtml" class="output-json" style="font-size:1rem;" v-html="displayOutputHtml"></pre>
          <div v-else-if="error" class="error-message">
            <div class="error-details">
              <strong style="color:#dc2626;">Invalid JSON</strong>
              <span>{{ error }}</span>
              <span v-if="errorLine !== null" class="error-location">
                Check near line {{ errorLine }}, position {{ errorPosition }}.
              </span>
            </div>
          </div>
          <div v-else class="placeholder text-gray-400">Output will appear here...</div>
        </div>
      </div>
    </div>

    <div class="actions-bar mt-4 flex justify-center">
      <button @click="formatJson" class="btn-action bg-blue-500 text-white font-semibold px-6 py-2 rounded-lg shadow">
        ≡ Format & Validate
      </button>
      <button
        @click="saveFormattedJson"
        :disabled="!output || saving"
        class="btn-action bg-emerald-600 text-white font-semibold px-6 py-2 rounded-lg shadow"
      >
        {{ saving ? 'Saving...' : 'Save Result' }}
      </button>
    </div>

    <p v-if="saveMessage" class="save-message">{{ saveMessage }}</p>

    <div v-if="stats" class="stats-bar">
      <div class="stat-item" v-if="stats.elementCount !== undefined">
        <span class="stat-label">Elements:</span>
        <span class="stat-value">{{ stats.elementCount }}</span>
      </div>
      <div class="stat-item" v-if="stats.size !== undefined">
        <span class="stat-label">Original Size:</span>
        <span class="stat-value">{{ formatSize(stats.size) }}</span>
      </div>
      <div class="stat-item" v-if="stats.formattedSize !== undefined">
        <span class="stat-label">Formatted Size:</span>
        <span class="stat-value">{{ formatSize(stats.formattedSize) }}</span>
      </div>
      <div class="stat-item" v-if="stats.minifiedSize !== undefined">
        <span class="stat-label">Minified Size:</span>
        <span class="stat-value">{{ formatSize(stats.minifiedSize) }}</span>
      </div>
      <div class="stat-item" v-if="stats.savings !== undefined">
        <span class="stat-label">Savings:</span>
        <span class="stat-value">{{ formatSize(stats.savings) }} ({{ stats.savingsPercent }}%)</span>
      </div>
    </div>

    <div v-if="isValid" class="valid-badge">
      ✓ Valid JSON
    </div>
  </div>
</template>

<script setup>
import { computed, ref, reactive } from 'vue'
import axios from 'axios'
import { authState } from '../services/auth'
import { saveResult } from '../services/savedResults'

const input = ref('')
const output = ref('')
const error = ref('')
const errorLine = ref(null)
const errorPosition = ref(null)
const autoFixTokens = ref('')
const repairedSourceHtml = ref('')
const stats = ref(null)
const isValid = ref(false)
const saveMessage = ref('')
const saving = ref(false)

const options = reactive({
  indentSize: 2,
  allowTrailingCommas: false
})

const AUTO_FORMAT_DELAY_MS = 400
let autoFormatTimer = null

const displayOutputHtml = computed(() => {
  if (repairedSourceHtml.value) {
    return repairedSourceHtml.value
  }

  return output.value ? escapeHtml(output.value) : ''
})

const scheduleAutoFormat = () => {
  if (autoFormatTimer) {
    clearTimeout(autoFormatTimer)
  }

  if (!input.value.trim()) {
    return
  }

  autoFormatTimer = setTimeout(() => {
    formatJson(true)
  }, AUTO_FORMAT_DELAY_MS)
}

const escapeHtml = (value) => {
  return String(value)
    .replace(/&/g, '&amp;')
    .replace(/</g, '&lt;')
    .replace(/>/g, '&gt;')
}

const getInsertedSegment = (original, fixed) => {
  if (!original || !fixed || original === fixed) {
    return ''
  }

  let prefixLen = 0
  while (
    prefixLen < original.length &&
    prefixLen < fixed.length &&
    original[prefixLen] === fixed[prefixLen]
  ) {
    prefixLen += 1
  }

  let suffixLen = 0
  while (
    suffixLen < original.length - prefixLen &&
    suffixLen < fixed.length - prefixLen &&
    original[original.length - 1 - suffixLen] === fixed[fixed.length - 1 - suffixLen]
  ) {
    suffixLen += 1
  }

  return fixed.slice(prefixLen, fixed.length - suffixLen)
}

const highlightFirstInsertedInFormatted = (formatted, inserted) => {
  const safeFormatted = String(formatted || '')
  const safeInserted = String(inserted || '')

  if (!safeFormatted) {
    return ''
  }

  if (!safeInserted) {
    return escapeHtml(safeFormatted)
  }

  const idx = safeFormatted.indexOf(safeInserted)
  if (idx === -1) {
    return escapeHtml(safeFormatted)
  }

  const head = safeFormatted.slice(0, idx)
  const middle = safeFormatted.slice(idx, idx + safeInserted.length)
  const tail = safeFormatted.slice(idx + safeInserted.length)
  return `${escapeHtml(head)}<span class="missing-char">${escapeHtml(middle)}</span>${escapeHtml(tail)}`
}

const highlightStructuralColons = (formatted, count = 1) => {
  const chars = Array.from(formatted || '')
  const highlightedIndexes = new Set()
  let inString = false
  let escaping = false
  let remaining = Math.max(0, Number(count) || 0)

  for (let i = 0; i < chars.length && remaining > 0; i += 1) {
    const ch = chars[i]

    if (inString) {
      if (escaping) {
        escaping = false
      } else if (ch === '\\') {
        escaping = true
      } else if (ch === '"') {
        inString = false
      }
      continue
    }

    if (ch === '"') {
      inString = true
      continue
    }

    if (ch === ':') {
      highlightedIndexes.add(i)
      remaining -= 1
    }
  }

  if (highlightedIndexes.size === 0) {
    return escapeHtml(formatted || '')
  }

  let html = ''
  for (let i = 0; i < chars.length; i += 1) {
    const escaped = escapeHtml(chars[i])
    if (highlightedIndexes.has(i)) {
      html += `<span class="missing-char">${escaped}</span>`
    } else {
      html += escaped
    }
  }

  return html
}

const highlightInsertedColonByContext = (formatted, original, fixed) => {
  const pretty = String(formatted || '')
  if (!pretty) {
    return ''
  }

  const source = String(original || '')
  const missingColonKeys = []
  const keyRegex = /([,{]\s*)"([^"\\]*(?:\\.[^"\\]*)*)"\s*"([^"\\]*(?:\\.[^"\\]*)*)"/g
  let match

  while ((match = keyRegex.exec(source)) !== null) {
    missingColonKeys.push(match[2])
  }

  const highlightedIndexes = new Set()
  let searchFrom = 0
  for (const key of missingColonKeys) {
    const keyToken = `"${key}"`
    const keyIdx = pretty.indexOf(keyToken, searchFrom)
    if (keyIdx === -1) {
      continue
    }

    const colonIdx = pretty.indexOf(':', keyIdx + keyToken.length)
    if (colonIdx !== -1) {
      highlightedIndexes.add(colonIdx)
      searchFrom = colonIdx + 1
    }
  }

  if (highlightedIndexes.size > 0) {
    const chars = Array.from(pretty)
    let html = ''
    for (let i = 0; i < chars.length; i += 1) {
      const escaped = escapeHtml(chars[i])
      if (highlightedIndexes.has(i)) {
        html += `<span class="missing-char">${escaped}</span>`
      } else {
        html += escaped
      }
    }
    return html
  }

  const originalColonCount = (String(original || '').match(/:/g) || []).length
  const fixedColonCount = (String(fixed || '').match(/:/g) || []).length
  const insertedColonCount = Math.max(1, fixedColonCount - originalColonCount)
  return highlightStructuralColons(pretty, insertedColonCount)
}

const highlightTrailingTokensInFormattedJson = (formatted, tokens) => {
  const tokenChars = String(tokens || '').replace(/\s+/g, '')
  if (!tokenChars) {
    return escapeHtml(formatted)
  }

  // Only highlight literal punctuation that can be mapped onto formatted JSON.
  if (!/^[\[\]{}:",]+$/.test(tokenChars)) {
    return escapeHtml(formatted)
  }

  const chars = Array.from(formatted)
  const highlightedIndexes = new Set()
  let tokenIndex = tokenChars.length - 1

  for (let i = chars.length - 1; i >= 0 && tokenIndex >= 0; i -= 1) {
    const ch = chars[i]

    if (/\s/.test(ch)) {
      continue
    }

    if (ch !== tokenChars[tokenIndex]) {
      return escapeHtml(formatted)
    }

    highlightedIndexes.add(i)
    tokenIndex -= 1
  }

  if (tokenIndex >= 0) {
    return escapeHtml(formatted)
  }

  let html = ''
  for (let i = 0; i < chars.length; i += 1) {
    const escaped = escapeHtml(chars[i])
    if (highlightedIndexes.has(i)) {
      html += `<span class="missing-char">${escaped}</span>`
    } else {
      html += escaped
    }
  }

  return html
}

const highlightOuterArrayWrap = (formatted) => {
  const chars = Array.from(formatted || '')
  let first = -1
  let last = -1

  for (let i = 0; i < chars.length; i += 1) {
    if (!/\s/.test(chars[i])) {
      first = i
      break
    }
  }

  for (let i = chars.length - 1; i >= 0; i -= 1) {
    if (!/\s/.test(chars[i])) {
      last = i
      break
    }
  }

  if (first < 0 || last < 0 || chars[first] !== '[' || chars[last] !== ']') {
    return escapeHtml(formatted || '')
  }

  let html = ''
  for (let i = 0; i < chars.length; i += 1) {
    const escaped = escapeHtml(chars[i])
    if (i === first || i === last) {
      html += `<span class="missing-char">${escaped}</span>`
    } else {
      html += escaped
    }
  }

  return html
}

const highlightArrayObjectWrap = (formatted) => {
  const chars = Array.from(formatted || '')
  if (chars.length === 0) {
    return ''
  }

  let arrayStart = -1
  let arrayEnd = -1

  for (let i = 0; i < chars.length; i += 1) {
    if (!/\s/.test(chars[i])) {
      arrayStart = i
      break
    }
  }

  for (let i = chars.length - 1; i >= 0; i -= 1) {
    if (!/\s/.test(chars[i])) {
      arrayEnd = i
      break
    }
  }

  if (arrayStart < 0 || arrayEnd < 0 || chars[arrayStart] !== '[' || chars[arrayEnd] !== ']') {
    return escapeHtml(formatted || '')
  }

  let objectStart = -1
  let objectEnd = -1

  for (let i = arrayStart + 1; i < arrayEnd; i += 1) {
    if (chars[i] === '{') {
      objectStart = i
      break
    }
  }

  for (let i = arrayEnd - 1; i > arrayStart; i -= 1) {
    if (chars[i] === '}') {
      objectEnd = i
      break
    }
  }

  const highlightedIndexes = new Set([arrayStart, arrayEnd])
  if (objectStart !== -1) {
    highlightedIndexes.add(objectStart)
  }
  if (objectEnd !== -1) {
    highlightedIndexes.add(objectEnd)
  }

  let html = ''
  for (let i = 0; i < chars.length; i += 1) {
    const escaped = escapeHtml(chars[i])
    if (highlightedIndexes.has(i)) {
      html += `<span class="missing-char">${escaped}</span>`
    } else {
      html += escaped
    }
  }

  return html
}

const highlightInsertedPunctuation = (formatted, insertedCommas = 0, highlightOuter = false) => {
  const chars = Array.from(formatted || '')
  const highlightedIndexes = new Set()

  if (highlightOuter) {
    let first = -1
    let last = -1

    for (let i = 0; i < chars.length; i += 1) {
      if (!/\s/.test(chars[i])) {
        first = i
        break
      }
    }

    for (let i = chars.length - 1; i >= 0; i -= 1) {
      if (!/\s/.test(chars[i])) {
        last = i
        break
      }
    }

    if (first >= 0 && last >= 0 && chars[first] === '[' && chars[last] === ']') {
      highlightedIndexes.add(first)
      highlightedIndexes.add(last)
    }
  }

  if (insertedCommas > 0) {
    let depth = 0
    let inString = false
    let escaping = false
    let remaining = insertedCommas

    for (let i = 0; i < chars.length && remaining > 0; i += 1) {
      const ch = chars[i]

      if (inString) {
        if (escaping) {
          escaping = false
        } else if (ch === '\\') {
          escaping = true
        } else if (ch === '"') {
          inString = false
        }
        continue
      }

      if (ch === '"') {
        inString = true
        continue
      }

      if (ch === '[' || ch === '{') {
        depth += 1
        continue
      }

      if (ch === ']' || ch === '}') {
        depth = Math.max(0, depth - 1)
        continue
      }

      if (ch === ',' && depth === 1) {
        highlightedIndexes.add(i)
        remaining -= 1
      }
    }
  }

  if (highlightedIndexes.size === 0) {
    return escapeHtml(formatted || '')
  }

  let html = ''
  for (let i = 0; i < chars.length; i += 1) {
    const escaped = escapeHtml(chars[i])
    if (highlightedIndexes.has(i)) {
      html += `<span class="missing-char">${escaped}</span>`
    } else {
      html += escaped
    }
  }

  return html
}

const highlightJsonFormatWithLeftoverRed = (rawInput) => {
  const text = String(rawInput || '')
  if (!text.trim()) {
    return ''
  }

  let depth = 0
  let inString = false
  let escaping = false
  let endIndex = -1

  for (let i = 0; i < text.length; i += 1) {
    const ch = text[i]

    if (inString) {
      if (escaping) {
        escaping = false
      } else if (ch === '\\') {
        escaping = true
      } else if (ch === '"') {
        inString = false
      }
      continue
    }

    if (ch === '"') {
      inString = true
      continue
    }

    if (ch === '[' || ch === '{') {
      depth += 1
    } else if (ch === ']' || ch === '}') {
      depth = Math.max(0, depth - 1)
    }

    if (depth === 0 && i > 0) {
      endIndex = i
      break
    }
  }

  if (endIndex === -1) {
    return `<span class="missing-char">${escapeHtml(text)}</span>`
  }

  const validPart = text.slice(0, endIndex + 1)
  const leftoverPart = text.slice(endIndex + 1)

  let formattedValid = validPart
  try {
    formattedValid = JSON.stringify(JSON.parse(validPart.trim()), null, 2)
  } catch {
    formattedValid = validPart
  }

  if (!leftoverPart.trim()) {
    return escapeHtml(formattedValid)
  }

  return `${escapeHtml(formattedValid)}<span class="missing-char">${escapeHtml(leftoverPart)}</span>`
}

const buildRepairedSourceHtml = (original, fixed, tokens = '', insertedCommas = 0) => {
  if (!fixed || original === fixed) {
    return ''
  }

  try {
    const parsed = JSON.parse(fixed)
    const prettyFixed = JSON.stringify(parsed, null, 2)
    const wrappedArrayObject = /wrapped in \[ \{\} \]/i.test(tokens)
    const wrapped = /wrapped in \[ \]/i.test(tokens)
    const inserted = /inserted missing commas/i.test(tokens) ? insertedCommas : 0

    if (wrappedArrayObject) {
      return highlightArrayObjectWrap(prettyFixed)
    }

    if (/inserted missing :|inserted missing colon/i.test(tokens)) {
      return highlightInsertedColonByContext(prettyFixed, original, fixed)
    }

    if (inserted > 0 || wrapped) {
      return highlightInsertedPunctuation(prettyFixed, inserted, wrapped)
    }

    if (wrapped) {
      return highlightOuterArrayWrap(prettyFixed)
    }

    return highlightTrailingTokensInFormattedJson(prettyFixed, tokens)
  } catch {
    // Fall back to raw-string diff highlight when fixed JSON cannot be parsed.
  }

  let prefixLen = 0
  while (
    prefixLen < original.length &&
    prefixLen < fixed.length &&
    original[prefixLen] === fixed[prefixLen]
  ) {
    prefixLen += 1
  }

  let suffixLen = 0
  while (
    suffixLen < original.length - prefixLen &&
    suffixLen < fixed.length - prefixLen &&
    original[original.length - 1 - suffixLen] === fixed[fixed.length - 1 - suffixLen]
  ) {
    suffixLen += 1
  }

  const head = fixed.slice(0, prefixLen)
  const middle = fixed.slice(prefixLen, fixed.length - suffixLen)
  const tail = fixed.slice(fixed.length - suffixLen)

  if (!middle) {
    return escapeHtml(fixed)
  }

  return `${escapeHtml(head)}<span class="missing-char">${escapeHtml(middle)}</span>${escapeHtml(tail)}`
}

const onInputChange = () => {
  output.value = ''
  error.value = ''
  errorLine.value = null
  errorPosition.value = null
  autoFixTokens.value = ''
  repairedSourceHtml.value = ''
  stats.value = null
  isValid.value = false
  scheduleAutoFormat()
}

const computeLineAndPositionFromIndex = (text, index) => {
  const normalized = text.replace(/\r\n/g, '\n')
  const safeIndex = Math.max(0, Math.min(index, normalized.length))
  const upto = normalized.slice(0, safeIndex)
  const lines = upto.split('\n')
  const line = lines.length
  const position = lines[lines.length - 1]?.length ?? 0
  return { line, position }
}

const normalizeJsonErrorMessage = (rawMessage) => {
  const trimmed = String(rawMessage)
    .replace(/\s*LineNumber:\s*\d+\s*\|\s*BytePositionInLine:\s*\d+\.?\s*$/i, '')
    .trim()

  if (/single JSON value|Expected end of data|invalid after a single JSON value/i.test(trimmed)) {
    return 'Multiple JSON values detected. Use an array, for example: [ {...}, {...} ].'
  }

  if (/Expected a ':'/i.test(trimmed)) {
    return 'Missing : after a property name. Please check your key/value pair.'
  }

  if (/Expected end of string/i.test(trimmed)) {
    return 'A string is not closed. Please add a closing quote (").'
  }

  if (/end of data/i.test(trimmed)) {
    return 'JSON appears incomplete. Please close any open quotes, braces, or brackets.'
  }

  return trimmed || 'Invalid JSON syntax.'
}

const buildClosingSuffix = (rawInput) => {
  const stack = []
  let inString = false
  let escaping = false

  for (const ch of rawInput) {
    if (inString) {
      if (escaping) {
        escaping = false
        continue
      }

      if (ch === '\\') {
        escaping = true
      } else if (ch === '"') {
        inString = false
      }
      continue
    }

    if (ch === '"') {
      inString = true
      continue
    }

    if (ch === '{' || ch === '[') {
      stack.push(ch)
      continue
    }

    if (ch === '}' && stack[stack.length - 1] === '{') {
      stack.pop()
      continue
    }

    if (ch === ']' && stack[stack.length - 1] === '[') {
      stack.pop()
    }
  }

  const closers = []
  for (let i = stack.length - 1; i >= 0; i -= 1) {
    closers.push(stack[i] === '{' ? '}' : ']')
  }

  return {
    closingSuffix: closers.join(''),
    inString,
    stack
  }
}

const shouldTryDirectWrapFallback = (rawMessage, rawInput) => {
  if (/single JSON value|Expected end of data|invalid after a single JSON value/i.test(rawMessage)) {
    return true
  }

  const trimmed = String(rawInput || '').trim()
  return /[\]}]\s*,\s*[\[{]|[\]}]\s*[\[{]/.test(trimmed)
}

const tryWrapMultipleRoots = (rawInput) => {
  const trimmed = String(rawInput || '').trim()
  if (!trimmed) {
    return null
  }

  const hasSeparatedRoots = /[\]}]\s*,\s*[\[{]|[\]}]\s*[\[{]/.test(trimmed)
  if (!hasSeparatedRoots) {
    return null
  }

  const normalizedRoots = trimmed
    .replace(/}\s*{/g, '},{')
    .replace(/\]\s*\[/g, '],[')

  const insertedCommas = (trimmed.match(/}\s*{|\]\s*\[/g) || []).length

  const wrapBase = (base) => {
    const suffixFix = buildClosingSuffix(base)
    const suffix = (suffixFix.inString ? '"' : '') + suffixFix.closingSuffix
    return [`[${base}]`, `[${base + suffix}]`]
  }

  const candidates = [...wrapBase(trimmed), ...wrapBase(normalizedRoots)]
  for (const candidate of candidates) {
    try {
      const parsed = JSON.parse(candidate)
      return {
        formatted: JSON.stringify(parsed, null, 2),
        tokens: insertedCommas > 0 ? 'wrapped in [ ] and inserted missing commas' : 'wrapped in [ ]',
        fixedInput: candidate,
        insertedCommas
      }
    } catch {
      // Continue trying next candidate.
    }
  }

  return null
}

const tryParseMultipleRootsLocally = (rawInput) => {
  const trimmed = String(rawInput || '').trim()
  if (!trimmed) {
    return null
  }

  // Targets patterns like: [..],[..],[..] and also glued roots like ][ or }{
  if (!/[\]}]\s*,\s*[\[{]|[\]}]\s*[\[{]/.test(trimmed)) {
    return null
  }

  const normalizedRoots = trimmed
    .replace(/}\s*{/g, '},{')
    .replace(/\]\s*\[/g, '],[')
  const insertedCommas = (trimmed.match(/}\s*{|\]\s*\[/g) || []).length

  const buildCandidates = (base) => {
    const suffixFix = buildClosingSuffix(base)
    const suffix = (suffixFix.inString ? '"' : '') + suffixFix.closingSuffix
    return [`[${base}]`, `[${base + suffix}]`]
  }

  const candidates = [...buildCandidates(trimmed), ...buildCandidates(normalizedRoots)]

  for (const candidate of candidates) {
    try {
      const parsed = JSON.parse(candidate)
      return {
        formatted: JSON.stringify(parsed, null, 2),
        fixedInput: candidate,
        tokens: insertedCommas > 0 ? 'wrapped in [ ] and inserted missing commas' : 'wrapped in [ ]',
        insertedCommas
      }
    } catch {
      // Try next candidate.
    }
  }

  return null
}

const tryAutoFixMultipleRootSequence = (rawInput) => {
  const text = String(rawInput || '')
  if (!text.trim()) {
    return null
  }

  const segments = []
  let buffer = ''
  let depth = 0
  let inString = false
  let escaping = false

  for (let i = 0; i < text.length; i += 1) {
    const ch = text[i]
    buffer += ch

    if (inString) {
      if (escaping) {
        escaping = false
      } else if (ch === '\\') {
        escaping = true
      } else if (ch === '"') {
        inString = false
      }
      continue
    }

    if (ch === '"') {
      inString = true
      continue
    }

    if (ch === '{' || ch === '[') {
      depth += 1
      continue
    }

    if (ch === '}' || ch === ']') {
      depth = Math.max(0, depth - 1)
    }

    if (depth === 0 && buffer.trim()) {
      segments.push(buffer)
      buffer = ''
    }
  }

  if (buffer.trim()) {
    segments.push(buffer)
  }

  if (segments.length < 2) {
    return null
  }

  const parsedSegments = []
  const fixedSegments = []
  let repairedCount = 0
  let insertedColon = false

  for (const segment of segments) {
    const cleaned = segment.trim().replace(/^,+\s*|\s*,+$/g, '')
    if (!cleaned) {
      continue
    }

    try {
      const parsed = JSON.parse(cleaned)
      parsedSegments.push(parsed)
      fixedSegments.push(cleaned)
      continue
    } catch {
      // Try repairing this segment.
    }

    const repaired = tryAutoFixIncompleteJson(cleaned)
    if (!repaired) {
      return null
    }

    try {
      const parsed = JSON.parse(repaired.fixedInput)
      parsedSegments.push(parsed)
      fixedSegments.push(repaired.fixedInput)
      repairedCount += 1
      if (/inserted missing :|inserted missing colon/i.test(repaired.tokens || '')) {
        insertedColon = true
      }
    } catch {
      return null
    }
  }

  if (parsedSegments.length < 2) {
    return null
  }

  const fixedInput = `[${fixedSegments.join(',')}]`
  const baseToken = 'wrapped in [ ] and inserted missing commas'
  return {
    formatted: JSON.stringify(parsedSegments, null, 2),
    fixedInput,
    tokens: insertedColon ? `${baseToken} and inserted missing :` : baseToken,
    insertedCommas: Math.max(1, parsedSegments.length - 1),
    repairedCount
  }
}

const tryFixMissingColonJson = (rawInput) => {
  const source = String(rawInput || '')
  if (!source.trim()) {
    return null
  }

  const withInsertedColon = source.replace(
    /("[^"\\]*(?:\\.[^"\\]*)*")\s*("[^"\\]*(?:\\.[^"\\]*)*")/g,
    '$1:$2'
  )

  if (withInsertedColon === source) {
    return null
  }

  const suffixFix = buildClosingSuffix(withInsertedColon)
  const suffix = (suffixFix.inString ? '"' : '') + suffixFix.closingSuffix
  const candidates = [
    withInsertedColon,
    withInsertedColon + suffix,
    `[${withInsertedColon}]`,
    `[${withInsertedColon + suffix}]`
  ]

  for (const candidate of candidates) {
    try {
      const parsed = JSON.parse(candidate)
      return {
        formatted: JSON.stringify(parsed, null, 2),
        fixedInput: candidate,
        tokens: 'inserted missing :',
        insertedCommas: 0
      }
    } catch {
      // Continue trying next candidate.
    }
  }

  return null
}

const tryWrapMissingArrayObject = (rawInput) => {
  const trimmed = String(rawInput || '').trim()
  if (!trimmed) {
    return null
  }

  if (trimmed.startsWith('{') || trimmed.startsWith('[')) {
    return null
  }

  // Focus on common key/value snippets where object+array wrappers are missing.
  if (!/^"[^"\\]*(?:\\.[^"\\]*)*"\s*:/.test(trimmed)) {
    return null
  }

  const candidate = `[{${trimmed}}]`
  try {
    const parsed = JSON.parse(candidate)
    return {
      formatted: JSON.stringify(parsed, null, 2),
      fixedInput: candidate,
      tokens: 'wrapped in [ {} ]',
      insertedCommas: 0
    }
  } catch {
    return null
  }
}

const tryAutoFixIncompleteJson = (rawInput) => {
  const { closingSuffix, inString, stack } = buildClosingSuffix(rawInput)

  const attempts = []
  const pushAttempt = (candidate, tokens) => {
    attempts.push({ candidate, tokens })
  }

  if (inString) {
    pushAttempt(rawInput + '"' + closingSuffix, '"' + closingSuffix)
  }

  pushAttempt(rawInput + closingSuffix, closingSuffix)
  pushAttempt(`[${rawInput + closingSuffix}]`, 'wrapped in [ ]')

  const trimmed = rawInput.replace(/\s+$/g, '')
  const fullyTrimmed = rawInput.trim()

  if (fullyTrimmed.length > 0) {
    const withoutTrailingComma = fullyTrimmed.replace(/,\s*$/g, '')
    pushAttempt(`[${withoutTrailingComma}]`, 'wrapped in [ ]')

    // Fix object members like "name""Laptop" -> "name":"Laptop"
    const withInsertedColon = rawInput.replace(
      /([,{]\s*)"([^"\\]*(?:\\.[^"\\]*)*)"\s*"([^"\\]*(?:\\.[^"\\]*)*)"/g,
      '$1"$2":"$3"'
    )
    if (withInsertedColon !== rawInput) {
      const colonFix = buildClosingSuffix(withInsertedColon)
      const colonSuffix = (colonFix.inString ? '"' : '') + colonFix.closingSuffix
      pushAttempt(withInsertedColon + colonSuffix, 'inserted missing :')
      pushAttempt(`[${withInsertedColon + colonSuffix}]`, 'wrapped in [ ] and inserted missing :')
    }

    const withInsertedCommas = withoutTrailingComma
      .replace(/}\s*{/g, '},{')
      .replace(/\]\s*\[/g, '],[')

    if (withInsertedCommas !== withoutTrailingComma) {
      const insertedCommas = (withoutTrailingComma.match(/}\s*{|\]\s*\[/g) || []).length
      pushAttempt(`[${withInsertedCommas}]`, 'wrapped in [ ] and inserted missing commas')
      attempts[attempts.length - 1].insertedCommas = insertedCommas

      const commaFix = buildClosingSuffix(withInsertedCommas)
      const commaSuffix = (commaFix.inString ? '"' : '') + commaFix.closingSuffix
      pushAttempt(
        `[${withInsertedCommas + commaSuffix}]`,
        'wrapped in [ ] and inserted missing commas'
      )
      attempts[attempts.length - 1].insertedCommas = insertedCommas

      const trimmedComma = withInsertedCommas.replace(/\s+$/g, '')
      if (trimmedComma.endsWith(':')) {
        pushAttempt(
          `[${withInsertedCommas + ' null' + commaSuffix}]`,
          'wrapped in [ ] and inserted missing commas'
        )
        attempts[attempts.length - 1].insertedCommas = insertedCommas
      }
    }
  }

  if (trimmed.endsWith(':')) {
    pushAttempt(rawInput + ' null' + closingSuffix, ' null' + closingSuffix)
    pushAttempt(rawInput + ' ""' + closingSuffix, ' ""' + closingSuffix)
    pushAttempt(rawInput + ' 0' + closingSuffix, ' 0' + closingSuffix)
  }

  if (trimmed.endsWith(',') && stack[stack.length - 1] === '{') {
    pushAttempt(rawInput + ' "_": null' + closingSuffix, ' "_": null' + closingSuffix)
  }

  if (trimmed.endsWith(',') && stack[stack.length - 1] === '[') {
    pushAttempt(rawInput + ' null' + closingSuffix, ' null' + closingSuffix)
  }

  if (!inString && trimmed.endsWith('"') && stack[stack.length - 1] === '{') {
    pushAttempt(rawInput + ': null' + closingSuffix, ': null' + closingSuffix)
  }

  const noTrailingComma = rawInput.replace(/,\s*$/g, '')
  if (noTrailingComma !== rawInput) {
    pushAttempt(noTrailingComma + closingSuffix, '(removed trailing comma)' + closingSuffix)
    pushAttempt(`[${noTrailingComma + closingSuffix}]`, 'wrapped in [ ]')
  }

  const seen = new Set()
  for (const attempt of attempts) {
    if (!attempt.tokens) {
      continue
    }

    if (seen.has(attempt.candidate)) {
      continue
    }
    seen.add(attempt.candidate)

    try {
      const parsed = JSON.parse(attempt.candidate)
      return {
        formatted: JSON.stringify(parsed, null, 2),
        tokens: attempt.tokens,
        fixedInput: attempt.candidate,
        insertedCommas: attempt.insertedCommas || 0
      }
    } catch {
      // Continue trying other repair strategies.
    }
  }

  return null
}

const tryAutoFixMultiLineJson = (rawInput) => {
  const lines = rawInput
    .replace(/\r\n/g, '\n')
    .split('\n')
    .map(line => line.trim())
    .filter(line => line.length > 0)

  if (lines.length < 2) {
    return null
  }

  const collected = []
  const tokenNotes = []
  const fixedLines = []

  for (let i = 0; i < lines.length; i += 1) {
    const line = lines[i]

    try {
      const parsed = JSON.parse(line)
      if (Array.isArray(parsed)) {
        collected.push(...parsed)
      } else {
        collected.push(parsed)
      }
      fixedLines.push(line)
      continue
    } catch {
      // Try repair below.
    }

    const repaired = tryAutoFixIncompleteJson(line)
    if (!repaired) {
      return null
    }

    try {
      const parsed = JSON.parse(repaired.fixedInput)
      if (Array.isArray(parsed)) {
        collected.push(...parsed)
      } else {
        collected.push(parsed)
      }

      fixedLines.push(repaired.fixedInput)

      if (repaired.tokens) {
        tokenNotes.push(`L${i + 1}: ${repaired.tokens}`)
      }
    } catch {
      return null
    }
  }

  if (collected.length === 0) {
    return null
  }

  return {
    formatted: JSON.stringify(collected, null, 2),
    tokens: tokenNotes.join(' | ') || 'wrapped lines in [ ]',
    fixedInput: fixedLines.join('\n'),
    line: 1,
    position: 1
  }
}

const clearAll = () => {
  if (autoFormatTimer) {
    clearTimeout(autoFormatTimer)
  }
  input.value = ''
  onInputChange()
}

const copyOutput = async () => {
  if (output.value) {
    await navigator.clipboard.writeText(output.value)
  }
}

const formatJson = async (isAuto = false) => {
  if (autoFormatTimer) {
    clearTimeout(autoFormatTimer)
  }

  if (!isAuto) {
    saveMessage.value = ''
  }

  if (!input.value.trim()) {
    error.value = 'Please enter JSON'
    output.value = ''
    autoFixTokens.value = ''
    repairedSourceHtml.value = ''
    stats.value = null
    isValid.value = false
    return
  }
  output.value = ''
  error.value = ''
  errorLine.value = null
  errorPosition.value = null
  autoFixTokens.value = ''
  repairedSourceHtml.value = ''
  stats.value = null
  isValid.value = false

  let localMulti = tryParseMultipleRootsLocally(input.value)
  if (!localMulti) {
    localMulti = tryAutoFixMultipleRootSequence(input.value)
  }
  if (localMulti) {
    output.value = localMulti.formatted
    autoFixTokens.value = localMulti.tokens
    repairedSourceHtml.value = buildRepairedSourceHtml(
      input.value,
      localMulti.fixedInput,
      localMulti.tokens,
      localMulti.insertedCommas
    )
    isValid.value = true
    stats.value = {
      elementCount: undefined,
      size: input.value.length,
      formattedSize: localMulti.formatted.length
    }
    return
  }

  try {
    const res = await axios.post('/api/JsonFormatter/validate', {
      Json: input.value,
      IndentSize: options.indentSize,
      AllowTrailingCommas: options.allowTrailingCommas
    }, {
      headers: { 'Content-Type': 'application/json' }
    })
    output.value = res.data.formatted
    isValid.value = res.data.valid
    stats.value = res.data.stats || null
    autoFixTokens.value = ''
    repairedSourceHtml.value = ''
    error.value = ''
    errorLine.value = null
    errorPosition.value = null
  } catch (err) {
    if (err.response && err.response.data) {
      const rawMessage = String(err.response.data.error || 'Invalid JSON')

      if (shouldTryDirectWrapFallback(rawMessage, input.value)) {
        const raw = String(input.value || '').trim()
        const { closingSuffix, inString } = buildClosingSuffix(raw)
        const suffix = (inString ? '"' : '') + closingSuffix
        const directCandidates = [`[${raw}]`, `[${raw + suffix}]`]

        for (const candidate of directCandidates) {
          try {
            const parsed = JSON.parse(candidate)
            const formatted = JSON.stringify(parsed, null, 2)
            output.value = formatted
            autoFixTokens.value = 'wrapped in [ ]'
            repairedSourceHtml.value = buildRepairedSourceHtml(input.value, candidate, autoFixTokens.value, 0)
            isValid.value = true
            error.value = ''
            errorLine.value = null
            errorPosition.value = null
            stats.value = {
              elementCount: undefined,
              size: input.value.length,
              formattedSize: formatted.length
            }
            return
          } catch {
            // Try next fallback candidate.
          }
        }
      }

      let repaired = tryWrapMultipleRoots(input.value)

      if (!repaired) {
        repaired = tryAutoFixMultipleRootSequence(input.value)
      }

      if (!repaired) {
        repaired = tryFixMissingColonJson(input.value)
      }

      if (!repaired) {
        repaired = tryWrapMissingArrayObject(input.value)
      }

      if (!repaired) {
        repaired = tryAutoFixIncompleteJson(input.value)
      }

      if (!repaired) {
        repaired = tryAutoFixMultiLineJson(input.value)
      }

      if (repaired) {
        output.value = repaired.formatted
        autoFixTokens.value = repaired.tokens
        repairedSourceHtml.value = buildRepairedSourceHtml(
          input.value,
          repaired.fixedInput,
          repaired.tokens,
          repaired.insertedCommas || 0
        )
        isValid.value = true
        error.value = ''
        const fixStart = Math.max(0, repaired.fixedInput.length - repaired.tokens.length)
        const fixLoc = computeLineAndPositionFromIndex(repaired.fixedInput, fixStart)
        errorLine.value = fixLoc.line
        errorPosition.value = fixLoc.position
        stats.value = {
          elementCount: undefined,
          size: input.value.length,
          formattedSize: repaired.formatted.length
        }
        return
      }

      if (/single JSON value|Expected end of data|invalid after a single JSON value/i.test(rawMessage)) {
        output.value = ''
        autoFixTokens.value = ''
        repairedSourceHtml.value = highlightJsonFormatWithLeftoverRed(input.value)
        error.value = ''
        errorLine.value = null
        errorPosition.value = null
        stats.value = null
        isValid.value = false
        return
      }

      error.value = normalizeJsonErrorMessage(rawMessage)
      autoFixTokens.value = ''
      repairedSourceHtml.value = ''
      const lineMatch = rawMessage.match(/LineNumber:\s*(\d+)/i)
      const posMatch = rawMessage.match(/BytePositionInLine:\s*(\d+)/i)
      const lineRaw = err.response.data.line ?? (lineMatch ? Number(lineMatch[1]) : null)
      const posRaw = err.response.data.position ?? (posMatch ? Number(posMatch[1]) : null)
      errorLine.value = lineRaw === null ? null : Number(lineRaw) + 1
      errorPosition.value = posRaw === null ? null : Number(posRaw) + 1
      output.value = ''
      stats.value = null
      isValid.value = false
    } else if (err.request) {
      error.value = 'No response from server. Make sure the API is running.'
      autoFixTokens.value = ''
      repairedSourceHtml.value = ''
      errorLine.value = null
      errorPosition.value = null
      output.value = ''
      stats.value = null
      isValid.value = false
    } else {
      error.value = err.message || 'Unknown error occurred'
      autoFixTokens.value = ''
      repairedSourceHtml.value = ''
      errorLine.value = null
      errorPosition.value = null
      output.value = ''
      stats.value = null
      isValid.value = false
    }
  }
}

const saveFormattedJson = async () => {
  if (!output.value) {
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
      toolType: 'json-formatter',
      title: 'Formatted JSON',
      input: input.value,
      output: output.value
    })

    saveMessage.value = 'Saved successfully.'
  } catch (err) {
    saveMessage.value = err.message || 'Failed to save result.'
  } finally {
    saving.value = false
  }
}

const formatSize = (bytes) => {
  if (bytes < 1024) return bytes + ' B'
  if (bytes < 1024 * 1024) return (bytes / 1024).toFixed(2) + ' KB'
  return (bytes / (1024 * 1024)).toFixed(2) + ' MB'
}
</script>

<style scoped>
/* Modern UI styles */
.json-formatter {
  width: 80vw;
  min-height: 60vh;
  margin: 40px auto;
  padding: 20px 0;
  background: linear-gradient(135deg, #b7cfe6 0%, #86a9ca 60%, #bae6fd 100%);
  border-radius: 0;
  box-shadow: none;
}
.header {
  text-align: center;
  margin-bottom: 24px;
}
.panel-header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 8px;
}
.editor-panel {
  margin-bottom: 18px;
}
.btn-clear, .btn-copy {
  font-size: 0.95rem;
  font-weight: 500;
  border: none;
  cursor: pointer;
  transition: background 0.2s;
}
.btn-action {
  font-size: 1.1rem;
  border: none;
  cursor: pointer;
  margin: 0 8px;
  transition: background 0.2s, color 0.2s;
}
/* .output-area {
  min-height: 120px;
  font-size: 1rem;
  margin-top: 4px;
} */
.error-message {
  color: #dc2626;
  font-size: 1rem;
  padding: 8px 0;
}
.placeholder {
  color: #9ca3af;
  font-size: 1rem;
}

.header p {
  color: #666;
}

.options-bar {
  display: flex;
  gap: 20px;
  margin-bottom: 15px;
  padding: 10px;
  background: #f5f5f5;
  border-radius: 6px;
}

.option-group {
  display: flex;
  align-items: center;
  gap: 8px;
}

.option-group select {
  padding: 4px 8px;
  border: 1px solid #ddd;
  border-radius: 4px;
}

.editor-container {
  display: grid;
  grid-template-columns: 1fr 1fr;
  gap: 15px;
  margin-bottom: 15px;
}

.editor-panel {
  display: flex;
  flex-direction: column;
}

.panel-header {
  display: flex;
  margin: 12px;
  justify-content: space-between;
  align-items: center;
  padding: 8px 12px;
  background: #2c3e50;
  color: #222;
  border-radius: 6px 6px 0 0;
  font-weight: 500;
}

.json-input {
  flex: 1;
  min-height: 300px;
  margin: 12px;
  padding: 12px;
  border: 3px solid #ddd;
  border-top: none;
  border-radius: 0 0 6px 6px;
  font-family: 'Consolas', 'Monaco', monospace;
  font-size: 14px;
  resize: vertical;
}

.output-area {
  flex: 1;
  min-height: 300px;
  margin: 12px;
  padding: 12px;
  border: 1px solid #ddd;
  border-radius: 6px;
  background: #fafafa;
  overflow: auto;
  text-align: left;
}

.output-area.has-error {
  background: #fff5f5;
}

.output-area pre {
  margin: 0;
  font-family: 'Consolas', 'Monaco', monospace;
  font-size: 14px;
  white-space: pre-wrap;
  word-break: break-word;
  text-align: left;
  color: #222;
}

.output-json {
  margin: 0;
  font-family: 'Consolas', 'Monaco', monospace;
  font-size: 14px;
  white-space: pre-wrap;
  word-break: break-word;
  text-align: left;
  color: #222;
}

.output-area :deep(.missing-char) {
  color: #b91c1c;
  font-weight: 800;
  background: #fee2e2;
  border-radius: 3px;
  padding: 0 1px;
}

.error-message {
  display: flex;
  align-items: flex-start;
  gap: 10px;
  color: #e74c3c;
}

.error-icon {
  font-size: 18px;
  font-weight: bold;
}

.error-details {
  display: flex;
  flex-direction: column;
  gap: 4px;
}

.error-location {
  font-size: 12px;
  color: #999;
}

.repaired-source-wrap {
  margin-top: 10px;
}

.repaired-source-label {
  margin: 0 0 6px;
  color: #7f1d1d;
  font-size: 0.86rem;
  font-weight: 700;
}

.repaired-source {
  margin: 0;
  padding: 8px;
  background: #fff1f2;
  border: 1px solid #fecdd3;
  border-radius: 6px;
  font-family: 'Consolas', 'Monaco', monospace;
  font-size: 13px;
  white-space: pre-wrap;
  word-break: break-word;
  color: #1f2937;
}

.repaired-source :deep(.missing-char) {
  color: #b91c1c;
  font-weight: 800;
  background: #fee2e2;
  border-radius: 3px;
  padding: 0 1px;
}

.json-input.input-error {
  border-color: #dc2626 !important;
  box-shadow: 0 0 0 2px rgba(220, 38, 38, 0.2);
  background: #fff7f7;
}

.left-repaired-wrap {
  margin: 0 12px 10px;
}

.left-repaired-label {
  margin: 0 0 6px;
  color: #7f1d1d;
  font-size: 0.84rem;
  font-weight: 700;
}

.left-repaired {
  margin: 0;
  padding: 8px;
  background: #fff1f2;
  border: 1px solid #fecdd3;
  border-radius: 6px;
  font-family: 'Consolas', 'Monaco', monospace;
  font-size: 12px;
  white-space: pre-wrap;
  word-break: break-word;
  color: #1f2937;
  max-height: 140px;
  overflow: auto;
}

.left-repaired :deep(.missing-char) {
  color: #b91c1c;
  font-weight: 800;
  background: #fee2e2;
  border-radius: 3px;
  padding: 0 1px;
}

.placeholder {
  color: #999;
  font-style: italic;
}

.btn-clear, .btn-copy {
  padding: 4px 12px;
  background: #3498db;
  color: white;
  border: none;
  border-radius: 4px;
  cursor: pointer;
  font-size: 12px;
}

.btn-clear:hover, .btn-copy:hover {
  background: #2980b9;
}

.actions-bar {
  display: flex;
  gap: 10px;
  margin-bottom: 15px;
  flex-wrap: wrap;
}

.btn-action {
  padding: 10px 20px;
  background: #2980b9;
  border: 1px solid #2980b9;
  border-radius: 6px;
  cursor: pointer;
  font-size: 14px;
  transition: all 0.2s;
}
/* 
.btn-action:hover {
  background: #2980b9;
} */

.btn-action.active {
  background: #3498db;
  color: white;
  border-color: #3498db;
}

.stats-bar {
  display: flex;
  gap: 20px;
  padding: 12px;
  background: #e8f5e9;
  border-radius: 6px;
  margin-bottom: 15px;
  flex-wrap: wrap;
}

.stat-item {
  display: flex;
  gap: 6px;
}

.stat-label {
  color: #666;
}

.stat-value {
  font-weight: 600;
  color: #2e7d32;
}

.valid-badge {
  display: inline-block;
  padding: 8px 16px;
  background: #4caf50;
  color: #222;
  border-radius: 20px;
  font-weight: 500;
}

.save-message {
  margin: 0 12px 10px;
  color: #0f5132;
  font-weight: 600;
}

@media (max-width: 768px) {
  .editor-container {
    grid-template-columns: 1fr;
  }
}
</style>
