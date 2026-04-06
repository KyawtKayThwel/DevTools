<template>
  <section class="auth-panel">
    <div class="auth-info" v-if="authState.user">
      <p class="welcome">Signed in as <strong>{{ authState.user.username }}</strong></p>
      <button type="button" @click="onLogout" class="btn-logout">Logout</button>
    </div>

    <form v-else class="auth-form" @submit.prevent="onSubmit">
      <h2>{{ mode === 'login' ? 'Login' : 'Register' }}</h2>
      <div class="inputs">
        <input v-model="username" type="text" placeholder="Username" required minlength="3" />
        <input v-model="password" type="password" placeholder="Password" required minlength="6" />
      </div>
      <div class="actions">
        <button type="submit">{{ mode === 'login' ? 'Login' : 'Create Account' }}</button>
        <button type="button" class="switch" @click="toggleMode">
          {{ mode === 'login' ? 'Need an account? Register' : 'Already have an account? Login' }}
        </button>
      </div>
      <p v-if="error" class="error">{{ error }}</p>
    </form>
  </section>
</template>

<script setup lang="ts">
import { ref } from 'vue'
import { authState, login, logout, register } from '../services/auth'

const mode = ref<'login' | 'register'>('login')
const username = ref('')
const password = ref('')
const error = ref('')

const toggleMode = () => {
  mode.value = mode.value === 'login' ? 'register' : 'login'
  error.value = ''
}

const onSubmit = async () => {
  error.value = ''
  try {
    if (mode.value === 'login') {
      await login(username.value.trim(), password.value)
    } else {
      await register(username.value.trim(), password.value)
    }

    password.value = ''
  } catch (err: any) {
    error.value = err.message || 'Authentication failed'
  }
}

const onLogout = async () => {
  await logout()
}
</script>

<style scoped>
.auth-panel {
  width: min(1100px, 92vw);
  margin: 14px auto;
  padding: 12px 16px;
  background: #ffffff;
  border: 1px solid #dbe2ea;
  border-radius: 10px;
}

.auth-form h2 {
  margin: 0 0 8px;
  font-size: 1.05rem;
  color: #0f172a;
}

.inputs {
  display: grid;
  grid-template-columns: 1fr 1fr;
  gap: 8px;
}

.inputs input {
  padding: 8px 10px;
  border: 1px solid #cbd5e1;
  border-radius: 6px;
}

.actions {
  margin-top: 10px;
  display: flex;
  gap: 8px;
  flex-wrap: wrap;
}

.actions button,
.btn-logout {
  border: none;
  border-radius: 6px;
  padding: 7px 10px;
  cursor: pointer;
  background: #0f766e;
  color: #fff;
  font-size: 0.85rem;
}

.actions .switch {
  background: #475569;
}

.auth-info {
  display: flex;
  justify-content: space-between;
  align-items: center;
  gap: 8px;
}

.welcome {
  margin: 0;
  color: #0f172a;
}

.error {
  margin: 8px 0 0;
  color: #b91c1c;
}

@media (max-width: 700px) {
  .inputs {
    grid-template-columns: 1fr;
  }
}
</style>
