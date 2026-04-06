<template>
  <section class="saved-panel">
    <div class="saved-head">
      <h2>Saved Results</h2>
      <button type="button" class="close-btn" @click="$emit('close')">Close</button>
    </div>

    <div class="saved-actions">
      <button type="button" @click="loadResults" :disabled="loading">
        {{ loading ? 'Refreshing...' : 'Refresh' }}
      </button>
      <span v-if="error" class="error">{{ error }}</span>
    </div>

    <p v-if="!loading && items.length === 0" class="empty">No saved results yet.</p>

    <div v-for="item in items" :key="item.id" class="saved-item">
      <div class="item-top">
        <div>
          <strong>{{ item.title || 'Untitled result' }}</strong>
          <p class="meta">{{ item.toolType }} • {{ formatDate(item.createdAt) }}</p>
        </div>
        <button type="button" class="delete-btn" @click="removeItem(item.id)">Delete</button>
      </div>
      <details>
        <summary>View Input / Output</summary>
        <div class="io-grid">
          <div>
            <h4>Input</h4>
            <pre>{{ item.input }}</pre>
          </div>
          <div>
            <h4>Output</h4>
            <pre>{{ item.output }}</pre>
          </div>
        </div>
      </details>
    </div>
  </section>
</template>

<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { deleteSavedResult, getSavedResults } from '../services/savedResults'

defineEmits<{ close: [] }>()

const items = ref<Array<{ id: number; toolType: string; title: string; input: string; output: string; createdAt: string }>>([])
const loading = ref(false)
const error = ref('')

const loadResults = async () => {
  loading.value = true
  error.value = ''
  try {
    items.value = await getSavedResults()
  } catch (err: any) {
    error.value = err.message || 'Unable to load saved results.'
  } finally {
    loading.value = false
  }
}

const removeItem = async (id: number) => {
  try {
    await deleteSavedResult(id)
    items.value = items.value.filter(x => x.id !== id)
  } catch (err: any) {
    error.value = err.message || 'Unable to delete item.'
  }
}

const formatDate = (iso: string) => {
  const date = new Date(iso)
  return date.toLocaleString()
}

onMounted(loadResults)
</script>

<style scoped>
.saved-panel {
  width: min(1200px, 96vw);
  margin: 0 auto 14px;
  padding: 14px;
  border: 1px solid #cbd5e1;
  background: #ffffff;
}

.saved-head {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 10px;
}

.saved-head h2 {
  margin: 0;
  color: #0f172a;
  font-size: 1.1rem;
}

.close-btn,
.saved-actions button,
.delete-btn {
  border: none;
  border-radius: 6px;
  background: #0f766e;
  color: #fff;
  padding: 6px 10px;
  cursor: pointer;
}

.delete-btn {
  background: #b91c1c;
}

.saved-actions {
  display: flex;
  gap: 8px;
  align-items: center;
  margin-bottom: 10px;
}

.error {
  color: #b91c1c;
  font-weight: 600;
}

.empty {
  color: #475569;
}

.saved-item {
  border: 1px solid #dbe2ea;
  padding: 10px;
  margin-bottom: 10px;
}

.item-top {
  display: flex;
  justify-content: space-between;
  align-items: flex-start;
  gap: 8px;
}

.meta {
  margin: 4px 0 0;
  font-size: 0.78rem;
  color: #64748b;
}

.io-grid {
  margin-top: 8px;
  display: grid;
  grid-template-columns: 1fr 1fr;
  gap: 10px;
}

.io-grid h4 {
  margin: 0 0 4px;
  font-size: 0.85rem;
}

.io-grid pre {
  margin: 0;
  white-space: pre-wrap;
  word-break: break-word;
  font-family: Consolas, Monaco, monospace;
  font-size: 0.8rem;
  background: #f8fafc;
  border: 1px solid #e2e8f0;
  padding: 8px;
  max-height: 180px;
  overflow: auto;
}

@media (max-width: 800px) {
  .io-grid {
    grid-template-columns: 1fr;
  }
}
</style>
