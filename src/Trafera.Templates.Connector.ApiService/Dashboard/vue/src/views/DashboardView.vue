<script setup lang="ts">
import EntityRow from '@/components/Dashboard/EntityRow.vue';

</script>

<template>
  <div class="dashboard-view">
    <EntityRow entityType="Customers" />
    <v-divider :thickness="2" class="my-2" />
    <EntityRow entityType="Orders" />
    <v-divider :thickness="2" class="my-2" />
    <EntityRow entityType="Products" />
  </div>
</template>

<style>
.dashboard-cards .v-col {
  padding: 16px;
}

.dashboard-card {
  padding: 1rem;
  text-align: center;
  align-items: center;
  justify-content: center;
}
</style>