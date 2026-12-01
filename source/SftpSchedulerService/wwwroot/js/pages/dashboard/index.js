createApp({
    data() {
        return {
            isLoading: true,
            jobTotalCount: 0,
            jobFailingCount: 0,
            jobLogTotalCount: 0,
            jobLogFailedCount: 0
        }
    },
    computed: {
        jobFailingPercentage() {
            return this.calculatePercentage(this.jobFailingCount, this.jobTotalCount);
        },
        jobFailingClass() {
            if (this.isLoading) return 'bg-secondary';
            return (this.jobFailingCount == 0 ? 'bg-success' : 'bg-danger');
        },
        jobFailingDescription() {
            if (this.isLoading) return '';
            if (this.jobFailingCount == 0) return 'All jobs are healthy';
            return this.formatPercentage(this.jobFailingPercentage) + ' of jobs failing';
        },
        failureRatePercentage() {
            return this.calculatePercentage(this.jobLogFailedCount, this.jobLogTotalCount);
        },
        failureRateText() {
            return this.formatPercentage(this.failureRatePercentage);
        },
        failureRateClass() {
            if (this.isLoading) return 'bg-secondary';
            if (this.jobLogFailedCount == 0) return 'bg-success';
            return (this.failureRatePercentage <= 10 ? 'bg-warning' : 'bg-danger');
        },
        failureRateDescription() {
            if (this.isLoading) return '';
            if (this.jobLogTotalCount == 0) return 'No job runs in the last 24 hours';
            return this.jobLogFailedCount + ' of ' + this.jobLogTotalCount + ' job runs failed';
        }
    },
    methods: {
        calculatePercentage(dividend, divisor) {
            var dividendNum = parseInt(dividend);
            var divisorNum = parseInt(divisor);
            if (!divisorNum) return 0;
            return dividendNum / divisorNum * 100;
        },
        formatPercentage(value) {
            // whole numbers display without decimals, otherwise one decimal place (but never round a non-zero value to 0)
            if (value > 0 && value < 0.1) return '< 0.1%';
            var rounded = Math.round(value * 10) / 10;
            return (Number.isInteger(rounded) ? rounded : rounded.toFixed(1)) + '%';
        },
        async loadStats() {
            this.isLoading = true;
            try {
                let result = await axios.get('/api/dashboard/stats');
                this.jobTotalCount = result.data.jobTotalCount;
                this.jobFailingCount = result.data.jobFailingCount;
                this.jobLogTotalCount = result.data.jobLogTotalCount24Hours;
                this.jobLogFailedCount = result.data.jobLogFailedCount24Hours;
            }
            catch (err) {
                UiHelpers.showErrorToast('Error', '', err.message);
            }
            finally {
                this.isLoading = false;
            }
        }
    },
    mounted: function () {
        UiHelpers.setPageHeader('Dashboard')
        this.loadStats();
    }
}).mount('#app-dashboard')
