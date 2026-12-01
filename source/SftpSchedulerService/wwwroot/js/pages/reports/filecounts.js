createApp({
    data() {
        return {
            jobs: [],
            isLoading: true,
            JOBTYPE_DOWNLOAD: JobTypes.Download,
            JOBTYPE_UPLOAD: JobTypes.Upload,
            endDate: null,
            startDate: null
        }
    },
    computed: {
        totalFileCount() {
            return this.jobs.reduce((total, job) => total + job.fileCount, 0);
        }
    },
    methods: {
        initialiseDataRangePicker() {
            var that = this;
            this.startDate = moment().add(-3, 'month');
            this.endDate = moment();
            $('input[name="daterange"]').daterangepicker({
                opens: 'left',
                startDate: this.startDate,
                endDate: this.endDate,
                locale: {
                    format: 'YYYY/MM/DD'
                }
            }, function (start, end, label) {
                that.startDate = start;
                that.endDate = end;
                that.loadJobs();
            });
        },
        async loadJobs() {
            this.isLoading = true;
            var s = this.startDate.format('YYYY-MM-DD');
            var e = this.endDate.format('YYYY-MM-DD');
            try {
                let result = await axios.get('/api/reports/filecounts?startDate=' + s + '&endDate=' + e);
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
        UiHelpers.setPageHeader('Reports / Files per job');
        this.initialiseDataRangePicker();
        this.loadJobs();
    }
}).mount('#app-reports-filecounts')
