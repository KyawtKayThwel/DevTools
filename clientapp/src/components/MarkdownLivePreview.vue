<template>
  <section class="markdown-live-preview">
    <header class="tool-header">
      <h2>Markdown Live Preview</h2>
      <p>Write Markdown on the left and see rendered output instantly on the right.</p>
    </header>

    <div class="editor-grid">
      <div class="panel">
        <div class="panel-head">
          <span>Markdown Input</span>
          <button type="button" @click="clearAll">Clear</button>
        </div>
        <textarea
          v-model="markdownText"
          class="markdown-input"
          placeholder="# Title&#10;**Bold**&#10;- List item"
          spellcheck="false"
        ></textarea>
      </div>

      <div class="panel">
        <div class="panel-head">
          <span>Live Preview</span>
          <div class="panel-actions">
            <button type="button" @click="copyMarkdown">Copy Source</button>
            <button type="button" @click="saveMarkdown" :disabled="saving">
              {{ saving ? 'Saving...' : 'Save' }}
            </button>
          </div>
        </div>
        <article class="preview" v-html="renderedHtml"></article>
      </div>
    </div>

    <p v-if="saveMessage" class="save-message">{{ saveMessage }}</p>
  </section>
</template>

<script setup lang="ts">
import { computed, ref } from 'vue'
import MarkdownIt from 'markdown-it'
import { authState } from '../services/auth'
import { saveResult } from '../services/savedResults'

const markdownText = ref(`# Markdown Live Preview\n\nType your content here and the preview updates while you type.\n\n## Example\n\n- Item one\n- Item two\n\n**Bold**, _italic_, and [links](https://example.com).`)

const markdown = new MarkdownIt({
  html: false,
  linkify: true,
  breaks: true,
  typographer: true
})

const renderedHtml = computed(() => markdown.render(markdownText.value))
const saveMessage = ref('')
const saving = ref(false)

const clearAll = () => {
  markdownText.value = ''
}

const copyMarkdown = async () => {
  if (!markdownText.value) return
  await navigator.clipboard.writeText(markdownText.value)
}

const saveMarkdown = async () => {
  if (!markdownText.value.trim()) {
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
      toolType: 'markdown-preview',
      title: 'Markdown Document',
      input: markdownText.value,
      output: renderedHtml.value
    })
    saveMessage.value = 'Saved successfully.'
  } catch (err: any) {
    saveMessage.value = err.message || 'Failed to save result.'
  } finally {
    saving.value = false
  }
}
</script>

<style scoped>
.markdown-live-preview {
  width: 80vw;
  min-height: 60vh;
  margin: 24px auto 40px;
  padding: 20px;
  background: linear-gradient(160deg, #fef9c3 0%, #b8b091 45%, #f8fafc 100%);
}

.tool-header {
  text-align: center;
  margin-bottom: 18px;
}

.tool-header h2 {
  margin: 0;
  color: #854d0e;
  font-size: 2rem;
}

.tool-header p {
  margin-top: 6px;
  color: #57534e;
}

.editor-grid {
  display: grid;
  grid-template-columns: 1fr 1fr;
  gap: 16px;
}

.panel {
  display: flex;
  flex-direction: column;
  min-height: 380px;
  background: #fff;
  border: 1px solid #e2e8f0;
}

.panel-head {
  display: flex;
  justify-content: space-between;
  align-items: center;
  padding: 10px 14px;
  border-bottom: 1px solid #e2e8f0;
  background: #fff7ed;
  color: #9a3412;
  font-weight: 600;
}

.panel-head button {
  border: none;
  border-radius: 6px;
  background: #f97316;
  color: #fff;
  padding: 6px 10px;
  font-size: 0.85rem;
  cursor: pointer;
}

.panel-head button:hover {
  background: #ea580c;
}

.panel-actions {
  display: flex;
  gap: 8px;
}

.markdown-input {
  flex: 1;
  border: none;
  padding: 14px;
  resize: none;
  font-family: Consolas, Monaco, monospace;
  font-size: 14px;
  line-height: 1.6;
  outline: none;
  color: #1f2937;
}

.preview {
  flex: 1;
  overflow: auto;
  padding: 16px;
  text-align: left;
  color: #111827;
  background: #fff;
  line-height: 1.65;
}

.preview :deep(h1),
.preview :deep(h2),
.preview :deep(h3),
.preview :deep(h4),
.preview :deep(h5),
.preview :deep(h6) {
  color: #000;
  font-weight: 700;
  line-height: 1.3;
  margin: 1rem 0 0.5rem;
}

.preview :deep(h1) {
  font-size: 2rem;
}

.preview :deep(h2) {
  font-size: 1.55rem;
}

.preview :deep(h3) {
  font-size: 1.3rem;
}

.preview :deep(h4) {
  font-size: 1.1rem;
}

.preview :deep(h5) {
  font-size: 1rem;
}

.preview :deep(h6) {
  font-size: 0.9rem;
}

.preview :deep(p) {
  margin: 0.55rem 0;
}

.preview :deep(strong) {
  font-weight: 800;
}

.preview :deep(em) {
  font-style: italic;
}

.preview :deep(ul),
.preview :deep(ol) {
  margin: 0.5rem 0 0.75rem 1.25rem;
}

.preview :deep(code) {
  background: #fef3c7;
  border-radius: 4px;
  padding: 2px 6px;
}

.preview :deep(pre) {
  background: #1f2937;
  color: #f9fafb;
  border-radius: 8px;
  padding: 12px;
  overflow: auto;
}

.preview :deep(blockquote) {
  border-left: 4px solid #f59e0b;
  margin: 0;
  padding: 6px 12px;
  color: #4b5563;
}

.save-message {
  margin: 10px 4px 0;
  color: #854d0e;
  font-weight: 600;
}

@media (max-width: 900px) {
  .editor-grid {
    grid-template-columns: 1fr;
  }

  .markdown-live-preview {
    width: 92vw;
  }
}
</style>
