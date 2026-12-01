createApp({
    data() {
        return {
            jobs: [],
            isLoading: true,
            JOBTYPE_DOWNLOAD: JobTypes.Download,
            JOBTYPE_UPLOAD: JobTypes.Upload
        }
    },
    methods: {
        formatDateTime(dt) {
            return UiHelpers.formatDateTime(dt);
        },
        async loadJobs() {
            this.isLoading = true;
            try {
                let result = await axios.get('/api/reports/failingjobs');
                this.jobs = result.data;
            }
            catch (err) {
                UiHelpers.showErrorToast('Error', '', err.message);
            }
            finally {
                this.isLoading = false;
            }
        },
    },
    mounted: function () {
        UiHelpers.setPageHeader('Reports / Failing jobs');
        this.loadJobs();
    }
}).mount('#app-reports-failingjobs')
