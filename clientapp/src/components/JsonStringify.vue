<template>
  <section class="json-stringify">
    <header class="tool-header">
      <h2>JSON Stringify Tool</h2>
      <p>Convert plain text to a JSON-safe string with escaped special characters.</p>
    </header>

    <div class="editor-grid">
      <div class="panel">
        <div class="panel-head">
          <span>Input Text</span>
          <button type="button" @click="clearAll">Clear</button>
        </div>
        <textarea
          v-model="inputText"
          class="editor"
          placeholder="Type or paste text here..."
          spellcheck="false"
        ></textarea>
      </div>

      <div class="panel">
        <div class="panel-head">
          <span>JSON String Output</span>
          <button type="button" @click="copyOutput" :disabled="!output">Copy</button>
        </div>
        <div class="output">
          <pre v-if="output">{{ output }}</pre>
          <p v-else class="placeholder">Output will appear here...</p>
        </div>
      </div>
    </div>

    <div class="actions">
      <button type="button" @click="stringifyText">Stringify Text</button>
      <button type="button" @click="saveStringified" :disabled="!output || saving">
        {{ saving ? 'Saving...' : 'Save Result' }}
      </button>
    </div>

    <p v-if="error" class="error">{{ error }}</p>
    <p v-if="saveMessage" class="save-message">{{ saveMessage }}</p>

    <div v-if="stats" class="stats">
      <span>Input Size: {{ formatSize(stats.inputSize) }}</span>
      <span>Output Size: {{ formatSize(stats.outputSize) }}</span>
      <span>Lines: {{ stats.lineCount }}</span>
    </div>
  </section>
</template>

<script setup>
import { ref } from 'vue'
import axios from 'axios'
import { authState } from '../services/auth'
import { saveResult } from '../services/savedResults'

const inputText = ref('')
const output = ref('')
const error = ref('')
const stats = ref(null)
const saveMessage = ref('')
const saving = ref(false)

const clearAll = () => {
  inputText.value = ''
  output.value = ''
  error.value = ''
  stats.value = null
}

const stringifyText = async () => {
  saveMessage.value = ''
  if (!inputText.value) {
    error.value = 'Please enter text to stringify'
    output.value = ''
    stats.value = null
    return
  }

  output.value = ''
  error.value = ''
  stats.value = null

  try {
    const res = await axios.post('/api/JsonFormatter/stringify', {
      Text: inputText.value
    }, {
      headers: { 'Content-Type': 'application/json' }
    })

    output.value = res.data.formatted
    stats.value = res.data.stats || null
  } catch (err) {
    if (err.response && err.response.data) {
      error.value = err.response.data.error || JSON.stringify(err.response.data)
    } else if (err.request) {
      error.value = 'No response from server. Make sure the API is running.'
    } else {
      error.value = err.message || 'Unknown error occurred'
    }
  }
}

const saveStringified = async () => {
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
      toolType: 'json-stringify',
      title: 'JSON Stringified Text',
      input: inputText.value,
      output: output.value
    })
    saveMessage.value = 'Saved successfully.'
  } catch (err) {
    saveMessage.value = err.message || 'Failed to save result.'
  } finally {
    saving.value = false
  }
}

const copyOutput = async () => {
  if (!output.value) return
  await navigator.clipboard.writeText(output.value)
}

const formatSize = (bytes) => {
  if (bytes < 1024) return `${bytes} B`
  if (bytes < 1024 * 1024) return `${(bytes / 1024).toFixed(2)} KB`
  return `${(bytes / (1024 * 1024)).toFixed(2)} MB`
}
</script>

<style scoped>
.json-stringify {
  width: 80vw;
  min-height: 54vh;
  margin: 24px auto 40px;
  padding: 20px;
  background: linear-gradient(155deg, #e0f2fe 0%, #ecfccb 50%, #f0fdf4 100%);
}

.tool-header {
  text-align: center;
  margin-bottom: 18px;
}

.tool-header h2 {
  margin: 0;
  color: #166534;
  font-size: 2rem;
}

.tool-header p {
  margin-top: 6px;
  color: #334155;
}

.editor-grid {
  display: grid;
  grid-template-columns: 1fr 1fr;
  gap: 16px;
}

.panel {
  background: #fff;
  border: 1px solid #cbd5e1;
  display: flex;
  flex-direction: column;
}

.panel-head {
  display: flex;
  justify-content: space-between;
  align-items: center;
  padding: 10px 14px;
  border-bottom: 1px solid #cbd5e1;
  background: #f0fdf4;
  color: #166534;
  font-weight: 600;
}

.panel-head button,
.actions button {
  border: none;
  border-radius: 8px;
  background: #16a34a;
  color: #fff;
  padding: 8px 12px;
  cursor: pointer;
}

.panel-head button:disabled {
  background: #94a3b8;
  cursor: not-allowed;
}

.panel-head button:hover:not(:disabled),
.actions button:hover {
  background: #15803d;
}

.editor {
  width: 100%;
  min-height: 220px;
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

.output {
  min-height: 220px;
  padding: 14px;
  background: #ffffff;
  overflow: auto;
}

.output pre {
  margin: 0;
  font-family: Consolas, Monaco, monospace;
  font-size: 14px;
  white-space: pre-wrap;
  word-break: break-word;
}

.placeholder {
  color: #64748b;
  margin: 0;
}

.actions {
  margin-top: 14px;
  display: flex;
  gap: 8px;
  flex-wrap: wrap;
}

.error {
  color: #b91c1c;
  margin-top: 10px;
}

.stats {
  display: flex;
  flex-wrap: wrap;
  gap: 16px;
  margin-top: 12px;
  font-weight: 600;
  color: #14532d;
}

.save-message {
  color: #14532d;
  margin-top: 8px;
  font-weight: 600;
}

@media (max-width: 900px) {
  .json-stringify {
    width: 92vw;
  }

  .editor-grid {
    grid-template-columns: 1fr;
  }
}
</style>
