<template>
  <section class="login-page">
    <div class="frame">
      <div v-if="authState.user" class="account-card">
        <p class="status-label">Current Session</p>
        <p class="welcome">Welcome back, <strong>{{ authState.user.username }}</strong></p>
        <button type="button" @click="onLogout" class="btn-primary">Logout</button>
      </div>

      <form v-else class="auth-card" @submit.prevent="onSubmit">
        <div class="card-head">
          <h3>{{ mode === 'login' ? 'Login to Continue' : 'Create Your Account' }}</h3>
          <p>{{ mode === 'login' ? 'Access saved results and sync your progress.' : 'Register to unlock save features.' }}</p>
        </div>

        <div class="mode-switch">
          <button
            type="button"
            class="mode-btn"
            :class="{ active: mode === 'login' }"
            @click="mode = 'login'"
          >
            Login
          </button>
          <button
            type="button"
            class="mode-btn"
            :class="{ active: mode === 'register' }"
            @click="mode = 'register'"
          >
            Register
          </button>
        </div>

        <div class="fields">
          <label>
            Username
            <input v-model="username" type="text" minlength="3" required />
          </label>
          <label>
            Password
            <input v-model="password" type="password" minlength="6" required />
          </label>
        </div>

        <div class="actions">
          <button type="submit" class="btn-primary" :disabled="loading">
            {{ loading ? 'Please wait...' : (mode === 'login' ? 'Login' : 'Create Account') }}
          </button>
        </div>

        <p v-if="error" class="error">{{ error }}</p>
      </form>
    </div>
  </section>
</template>

<script setup lang="ts">
import { ref } from 'vue'
import { authState, login, logout, register } from '../services/auth'

const mode = ref<'login' | 'register'>('login')
const username = ref('')
const password = ref('')
const error = ref('')
const loading = ref(false)

const onSubmit = async () => {
  error.value = ''
  loading.value = true
  try {
    if (mode.value === 'login') {
      await login(username.value.trim(), password.value)
    } else {
      await register(username.value.trim(), password.value)
    }

    password.value = ''
  } catch (err: any) {
    error.value = err.message || 'Authentication failed'
  } finally {
    loading.value = false
  }
}

const onLogout = async () => {
  await logout()
}
</script>

<style scoped>
.login-page {
  width: min(420px, 88vw);
  margin: 12px auto;
  padding-top: 40px;
}

.frame {
  display: block;
  min-height: 330px;
  border: 1px solid #d9dee7;
  border-radius: 16px;
  overflow: hidden;
  background: linear-gradient(155deg, #f8fafc 0%, #ffffff 100%);
  box-shadow: 0 20px 44px rgba(15, 23, 42, 0.12);
}

.auth-card,
.account-card {
  padding: 10px;
  display: flex;
  flex-direction: column;
  justify-content: center;
}

.card-head h3 {
  margin: 0;
  color: #0f172a;
  font-size: 1.1rem;
}

.card-head p {
  margin: 6px 0 10px;
  color: #475569;
  font-size: 0.85rem;
}

.status-label {
  margin: 0 0 6px;
  font-size: 0.76rem;
  color: #0f766e;
  text-transform: uppercase;
  letter-spacing: 0.08em;
  font-weight: 700;
}

.mode-switch {
  display: grid;
  grid-template-columns: 1fr 1fr;
  background: #edf2f7;
  border-radius: 999px;
  padding: 3px;
  margin-bottom: 10px;
}

.mode-btn {
  border: none;
  border-radius: 999px;
  background: transparent;
  padding: 6px 8px;
  cursor: pointer;
  color: #334155;
  font-weight: 700;
  font-size: 0.74rem;
}

.mode-btn.active {
  background: #0b4f6c;
  color: #fff;
}

.fields {
  display: flex;
  flex-direction: column;
  gap: 8px;
}

.fields label {
  display: flex;
  flex-direction: column;
  gap: 4px;
  color: #0f172a;
  font-weight: 600;
  font-size: 0.8rem;
}

.fields input {
  border: 1px solid #c7d2e0;
  border-radius: 8px;
  padding: 8px 9px;
  font-size: 0.82rem;
}

.fields input:focus {
  outline: 2px solid #bae6fd;
  border-color: #0ea5e9;
}

.actions {
  margin-top: 10px;
  display: flex;
  justify-content: center;
}

.btn-primary {
  border: none;
  border-radius: 8px;
  background: linear-gradient(120deg, #0b4f6c 0%, #0f766e 100%);
  color: #fff;
  padding: 8px 12px;
  min-width: 140px;
  cursor: pointer;
  font-weight: 700;
  font-size: 0.78rem;
}

.btn-primary:disabled {
  background: #94a3b8;
  cursor: not-allowed;
}

.error {
  color: #b91c1c;
  margin: 8px 0 0;
  font-size: 0.78rem;
}

.welcome {
  margin: 0 0 10px;
  color: #0f172a;
  font-size: 0.9rem;
}

@media (max-width: 800px) {
  .auth-card,
  .account-card {
    padding: 10px;
  }
}
</style>
