createApp({
    data() {
        return {
            filter: '',
            filteredHosts: [],
            hosts: [],
            isLoading: true,
            selectedHost: new HostModel()
        }
    },
    watch: {
        filter: UiHelpers.debounce(function (text) {
            this.updateFilter();
        }, 100)
    },
    methods: {
        async deleteHost(hostIdHash) {
            var that = this;
            this.isLoading = true;

            if (this.selectedHost != null && hostIdHash.length > 0) {

                let result = await axios.delete('/api/hosts/' + hostIdHash)
                    .then(response => {
                        that.loadHosts();

                    })
                    .catch(err => {
                        UiHelpers.showErrorToast('Error', '', err.message);
                        that.isLoading = false;
                    })
                    .then(response => {
                        $('#modal-delete-host').modal('toggle');
                    });
            }
        },
        async loadHosts() {
            this.isLoading = true;

            let result = await axios.get('/api/hosts')
                .catch(err => {
                    UiHelpers.showErrorToast('Error', '', err.message);
                    this.isLoading = false;
                });

            this.hosts = result.data;
            this.updateFilter();
            this.isLoading = false;

        },
        showDeleteDialog(host) {

            if (host.jobCount > 0) {
                UiHelpers.showErrorToast('Error', '', 'You cannot a delete a host that has attached jobs');
                return;
            }

            this.selectedHost = host;
            $('#modal-delete-host').modal();

        },
        updateFilter() {

            if (this.filter.length == 0) {
                this.filteredHosts = this.hosts;
            }
            else {
                var text = this.filter.toLowerCase();
                this.filteredHosts = this.hosts.filter((el) =>
                    (el.name || '').toLowerCase().includes(text) || (el.host || '').toLowerCase().includes(text));
            }
        }
    },
    mounted: function () {
        UiHelpers.setPageHeader('Hosts')
        this.isLoading = false;
        this.loadHosts();
    }
}).mount('#app-host')