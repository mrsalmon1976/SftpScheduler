const { createApp } = Vue

const emitter = mitt();

var JobTypes = {};
Object.defineProperty(JobTypes, "Download", {
    value: "1",
    writable: false,
    enumerable: true,
    configurable: false 
});
Object.defineProperty(JobTypes, "Upload", {
    value: "2",
    writable: false,
    enumerable: true,
    configurable: false
});

var UserRoles = {};
Object.defineProperty(UserRoles, "Admin", {
    value: "Admin",
    writable: false,
    enumerable: true,
    configurable: false
});
Object.defineProperty(UserRoles, "User", {
    value: "User",
    writable: false,
    enumerable: true,
    configurable: false
});

var BusMessages = {};
Object.defineProperty(BusMessages, "PageHeader", {
    value: "PageHeader",
    writable: false,
    enumerable: true,
    configurable: false
});


class UiHelpers
{
    static formatDateTime(dt) {
        var dt = moment(dt);
        if (dt.isValid()) {
            return dt.format('YYYY-MM-DD HH:mm:ss')
        }
        return '';
    };

    static setPageHeader(headerText) {
        emitter.emit(BusMessages.PageHeader, headerText);
    };

    static showErrorToast(title, subtitle, message, delayInMilliseconds = 0) {
        var autoHide = (delayInMilliseconds > 0);
        $(document).Toasts('create', {
            class: 'bg-danger',
            title: title,
            subtitle: subtitle,
            body: message,
            autohide: autoHide,
            delay: delayInMilliseconds
        });
    };

    static showSuccessToast(title, subtitle, message) {
        $(document).Toasts('create', {
            class: 'bg-success',
            title: title,
            subtitle: subtitle,
            body: message,
            autohide: true,
            delay: 2000
        });
    };

    static showWarningToast(title, subtitle, message) {
        $(document).Toasts('create', {
            class: 'bg-warning',
            title: title,
            subtitle: subtitle,
            body: message,
            autohide: true,
            delay: 2000
        });
    };

    static debounce(fn, delay) {
        var timeoutID = null
        return function () {
            clearTimeout(timeoutID)
            var args = arguments
            var that = this
            timeoutID = setTimeout(function () {
                fn.apply(that, args)
            }, delay)
        }
    };
};

class ValidationUtils {

    static isEmailValid(email) {
        const re = /^[A-Z0-9._%+-]+@[A-Z0-9.-]+\.[A-Z]{2,}$/i;
        return re.test(email);
    }

    // host name (e.g. "mail" or "mail.domain.com") or IPv4 address - no protocol, port, path or spaces
    static isHostValid(host) {
        const re = /^(?=.{1,253}$)[A-Z0-9]([A-Z0-9-]{0,61}[A-Z0-9])?(\.[A-Z0-9]([A-Z0-9-]{0,61}[A-Z0-9])?)*$/i;
        return re.test(host);
    }

};

// header island
createApp({
    data() {
        return {
            pageHeader: 'Loading...'
        }
    },
    methods: {
    },
    mounted: function () {
        emitter.on(BusMessages.PageHeader, headerText => {
            this.pageHeader = headerText;
        });
    }
}).mount('#app-header')


// top menu island
createApp({
    data() {
        return {
            jobNotificationBadgeClass: 'badge-success',
            jobNotifications: [],
            showNotifications: false,
            versionInfo: null,
            notificationCount: 0
        }
    },
    methods: {
        async loadJobNotifications(forceReload) {
            var url = '/api/notifications/jobs';
            if (forceReload) {
                url = url + '?forceReload=true'
            }

            try {
                let result = await axios.get(url);
                this.jobNotifications = this.resetJobNotificationStyles(result.data || []);
            }
            catch (err) {
                UiHelpers.showErrorToast('Error', '', err.message);
                this.jobNotifications = [];
            }
        },
        async loadUpdateCheck() {
            // the version check is non-essential (and may fail when GitHub rate limits), so failures are silent
            try {
                let result = await axios.get('/api/update/check');
                this.versionInfo = result.data;
            }
            catch (err) {
                console.log('Unable to load version information: ' + err.message);
                this.versionInfo = null;
            }
        },
        async reloadNotifications(forceReload) {
            await this.loadJobNotifications(forceReload);
            await this.loadUpdateCheck();
            var isNewVersionAvailable = (this.versionInfo != null && this.versionInfo.isNewVersionAvailable === true);
            this.showNotifications = (this.jobNotifications.length > 0 || isNewVersionAvailable);
            this.notificationCount = this.jobNotifications.length + (isNewVersionAvailable ? 1 : 0);
        },
        resetJobNotificationStyles(notifications) {
            var badgeClass = '';
            for (var i = 0; i < notifications.length; i++) {

                var jn = notifications[i];

                if (jn.notificationType == 'Error') {
                    if (badgeClass.length == 0) badgeClass = 'badge-danger';
                    jn.textClass = 'text-danger';
                    jn.text = '[' + jn.jobName + '] failed on it\'s last execution';
                }
                else if (jn.notificationType == 'Warning') {
                    if (badgeClass.length == 0) badgeClass = 'badge-warning';
                    jn.textClass = 'text-warning';
                    jn.text = '[' + jn.jobName + '] failed in the last 24 hours';
                }
            }
            if (badgeClass.length == 0) badgeClass = 'badge-success';
            this.jobNotificationBadgeClass = badgeClass;
            return notifications;
        }
    },
    async mounted() {
        await this.reloadNotifications(false);
    }
}).mount('#app-menu')


// navigation menu island
createApp({
    data() {
        return {
            reportMenuClasses: [],
            reportSubMenuStyle: 'none'
        }
    },
    methods: {
        async syncMenu() {
            var path = window.location.pathname;
            if (path.indexOf('/reports/') == 0) {
                this.reportMenuClasses = ['menu-open', 'menu-is-opening'];
                this.reportSubMenuStyle = 'block';
            }
        }
    },
    mounted: function () {
        this.syncMenu();
    }
}).mount('#app-navigation')

