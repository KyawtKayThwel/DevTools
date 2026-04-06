<script setup lang="ts">
import { ref, watch } from 'vue'
import { authState, logout } from './services/auth'
import LoginPage from './components/LoginPage.vue'
import SavedResultsPanel from './components/SavedResultsPanel.vue'
import JsonFormatter from './components/JsonFormatter.vue'
import JsonStringify from './components/JsonStringify.vue'
import MarkdownLivePreview from './components/MarkdownLivePreview.vue'
import TextDiffChecker from './components/TextDiffChecker.vue'

type ToolKey = 'jsonFormatter' | 'jsonStringify' | 'markdownPreview' | 'textDiff'

const activeTool = ref<ToolKey>('jsonFormatter')
const showSavedResults = ref(false)
const showLoginPage = ref(false)

const navItems: Array<{ key: ToolKey; label: string }> = [
  { key: 'jsonFormatter', label: 'JSON Formatter & Validator' },
  { key: 'jsonStringify', label: 'JSON Stringify Tool' },
  { key: 'markdownPreview', label: 'Markdown Live Preview' },
  { key: 'textDiff', label: 'Text Diff Checker' }
]

const onLogout = async () => {
  showSavedResults.value = false
  await logout()
}

const onToggleSavedResults = () => {
  if (!authState.user) {
    showSavedResults.value = false
    showLoginPage.value = true
    return
  }

  showSavedResults.value = !showSavedResults.value
}

watch(
  () => authState.user,
  (user) => {
    if (user) {
      showLoginPage.value = false
    }
  }
)

</script>

<template>
  <main class="tools-page">
    <template v-if="showLoginPage && !authState.user">
      <section class="login-route">
        <div class="login-route-head">
          <button type="button" class="back-btn" @click="showLoginPage = false">Back to Tools</button>
        </div>
        <LoginPage />
      </section>
    </template>

    <template v-else>
    <nav class="tools-nav" aria-label="Tool navigation">
      <div class="nav-head">
        <div>
          <p class="nav-kicker">Developer Utilities</p>
          <h1 class="nav-title">Tool Navigation</h1>
        </div>
        <div class="nav-user-actions">
          <template v-if="authState.user">
            <span class="nav-user">{{ authState.user.username }}</span>
            <button type="button" class="nav-logout" @click="onLogout">Logout</button>
          </template>
          <button
            v-else
            type="button"
            class="nav-login"
            @click="showLoginPage = true"
          >
            Login / Register (Save)
          </button>
        </div>
      </div>

      <div class="nav-grid">
      <template v-if="!showSavedResults">
        <button
          v-for="(item, index) in navItems"
          :key="item.key"
          type="button"
          class="nav-btn"
          :class="{ active: activeTool === item.key }"
          @click="activeTool = item.key; showSavedResults = false"
        >
          <span class="nav-index">0{{ index + 1 }}</span>
          <span class="nav-label">{{ item.label }}</span>
        </button>
      </template>

      <button
        type="button"
        class="nav-btn"
        :class="{ active: showSavedResults }"
        @click="onToggleSavedResults"
      >
        <span class="nav-index">05</span>
        <span class="nav-label">{{ showSavedResults ? 'Hide Saved Results' : 'View Saved Results (Login)' }}</span>
      </button>
      </div>
    </nav>

    <SavedResultsPanel v-if="showSavedResults" @close="showSavedResults = false" />

    <section v-show="!showSavedResults && activeTool === 'jsonFormatter'">
      <JsonFormatter />
    </section>
    <section v-show="!showSavedResults && activeTool === 'jsonStringify'">
      <JsonStringify />
    </section>
    <section v-show="!showSavedResults && activeTool === 'markdownPreview'">
      <MarkdownLivePreview />
    </section>
    <section v-show="!showSavedResults && activeTool === 'textDiff'">
      <TextDiffChecker />
    </section>
    </template>
  </main>
</template>

<style scoped>
.tools-page {
  width: 100%;
  padding: 0 0 40px;
}

.login-route {
  width: 100%;
}

.login-route-head {
  width: min(420px, 88vw);
  margin: 0 auto;
  padding-top: 10px;
}

.back-btn {
  border: 1px solid #334155;
  border-radius: 999px;
  background: #f8fafc;
  color: #0f172a;
  padding: 5px 10px;
  font-size: 0.76rem;
  cursor: pointer;
}

.back-btn:hover {
  background: #e2e8f0;
}

.tools-nav {
  width: 100%;
  margin: 0 0 18px;
  padding: 14px 24px;
  background: linear-gradient(130deg, #0f172a 0%, #1e293b 40%, #164e63 100%);
  border: 1px solid #0b1f33;
  border-radius: 0;
  box-shadow: 0 14px 30px rgba(2, 8, 23, 0.24);
  box-sizing: border-box;
}

.nav-head {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 12px;
}

.nav-user-actions {
  display: flex;
  align-items: center;
  gap: 10px;
}

.nav-user {
  color: #e2e8f0;
  font-size: 0.86rem;
  font-weight: 600;
}

.nav-logout {
  border: 1px solid #475569;
  border-radius: 999px;
  background: #f8fafc;
  color: #0f172a;
  padding: 4px 10px;
  font-size: 0.75rem;
  cursor: pointer;
}

.nav-logout:hover {
  background: #e2e8f0;
}

.nav-login {
  border: 1px solid #475569;
  border-radius: 999px;
  background: #f8fafc;
  color: #0f172a;
  padding: 4px 10px;
  font-size: 0.75rem;
  cursor: pointer;
}

.nav-login:hover {
  background: #e2e8f0;
}

.nav-kicker {
  margin: 0;
  font-size: 1rem;
  letter-spacing: 0.08em;
  text-transform: uppercase;
  color: #93c5fd;
  font-weight: 700;
}

.nav-title {
  margin: 2px 0 0;
  font-size: 1.3rem;
  line-height: 1.1;
  color: #f8fafc;
}

.nav-grid {
  display: flex;
  flex-wrap: wrap;
  justify-content: center;
  gap: 10px;
}

.nav-btn {
  border: 1px solid #334155;
  border-radius: 999px;
  background: rgba(248, 250, 252, 0.94);
  color: #0f172a;
  padding: 5px 8px;
  display: flex;
  align-items: center;
  justify-content: center;
  gap: 8px;
  text-align: center;
  font-size: 0.72rem;
  font-weight: 600;
  cursor: pointer;
  min-width: 180px;
  transition: transform 0.15s ease, background-color 0.15s ease, color 0.15s ease, box-shadow 0.15s ease;
}

.nav-index {
  flex: 0 0 auto;
  font-size: 0.56rem;
  border-radius: 999px;
  padding: 1px 5px;
  background: #dbeafe;
  color: #1e3a8a;
  letter-spacing: 0.04em;
}

.nav-label {
  line-height: 1.25;
}

.nav-btn:hover {
  transform: translateY(-1px) scale(1.01);
  background: #e2e8f0;
  box-shadow: 0 6px 12px rgba(15, 23, 42, 0.2);
}

.nav-btn.active {
  background: #0f766e;
  color: #fff;
  border-color: #14b8a6;
}

.nav-btn.active .nav-index {
  background: rgba(15, 23, 42, 0.32);
  color: #ecfeff;
}

@media (max-width: 600px) {
  .nav-head {
    flex-direction: column;
    align-items: flex-start;
    gap: 8px;
  }

  .tools-nav {
    padding: 12px;
  }

  .nav-btn {
    padding: 6px 8px;
    font-size: 0.7rem;
    min-width: 150px;
  }
}
</style>
