<script setup lang="ts">
import { ref, onMounted } from 'vue';

const props = defineProps<{
    entityType: string;
}>();


const totalCount = ref(0);
const failureCount = ref(0);
const latestUpdate = ref('');

const updateAlert = ref(false);

const getEntityStats = () => {
    // Placeholder for fetching entity stats based on entityType
    // In a real application, this would likely involve an API call
    totalCount.value = 1200;
    failureCount.value = 35;
    latestUpdate.value = '2024-05-01T12:00:00Z';

    if (isNaN(Date.parse(latestUpdate.value))) {
        console.error('Invalid date format for latestUpdate:', latestUpdate.value);
        updateAlert.value = true; // Set alert if date is invalid
        return;
    }
    //if latest update is older than 24 hours, set updateAlert to true
    updateAlert.value = new Date(latestUpdate.value) < new Date(Date.now() - 24 * 60 * 60 * 1000);
};

onMounted(() => {
    // Fetch entity stats when the component is mounted
    getEntityStats();
});
</script>

<template>
    <span class="entity-header">{{ entityType }}</span>
    <v-row class="dashboard-cards">
        <v-col class="d-flex">
            <v-sheet :rounded="true" class="flex-fill dashboard-card border-md" :class="totalCount == 0 ? 'border-alert' : 'border-normal'">
                <h3>Total Count</h3>
                <h2> {{ totalCount }}</h2>
            </v-sheet>
        </v-col>
        <v-col class="d-flex">
            <v-sheet :rounded="true" class="flex-fill dashboard-card border-md" :class="failureCount > 0 ? 'border-alert' : 'border-normal'">
                <h3>Failure Count</h3>
                <h2> {{ failureCount }}</h2>
            </v-sheet>
        </v-col>
        <v-col class="d-flex">
            <v-sheet :rounded="true" class="flex-fill dashboard-card border-md" :class="updateAlert ? 'border-alert' : 'border-normal'">
                <h3>Last Updated</h3>
                <h2> {{ new Date(latestUpdate).toLocaleString() }}</h2>
            </v-sheet>
        </v-col>
    </v-row>
</template>

<style scoped>
.entity-header {
    color: #002540;
    font-weight: 500;
    font-size: 1.5rem;
}

.border-normal {
    border-color: #00AED7;
}

.border-alert {
    border-color: #EE5525;
}
</style>