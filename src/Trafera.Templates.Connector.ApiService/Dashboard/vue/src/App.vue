<script setup lang="ts">
import { computed } from 'vue'
import { useRoute } from 'vue-router'

const route = useRoute()
const currentRouteName = computed(() => route.name)

</script>

<template>
  <v-app class="app">
    <v-layout>
      <v-app-bar color="primary">
        <v-toolbar-title>Templates Connector Dashboard</v-toolbar-title>
      </v-app-bar>
      <v-main>
        <div class="main-container">
          <RouterView :routeName="currentRouteName" />
        </div>
      </v-main>
    </v-layout>
  </v-app>
</template>

<style scoped>
.app {
  background-color: rgba(234, 222, 216, 0.5);
}

.main-container {
  padding: 16px;
}
</style>
