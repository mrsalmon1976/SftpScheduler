namespace SftpSchedulerService.Models.UserAuditLog
{
    public class UserAuditLogViewModel
    {
        public UserAuditLogViewModel()
        {
            this.UserId = String.Empty;
            this.PropertyName = String.Empty;
            this.FromValue = String.Empty;
            this.ToValue = String.Empty;
            this.UserName = String.Empty;
        }

        public int Id { get; set; }

        public string UserId { get; set; }

        public string PropertyName { get; set; }

        public string FromValue { get; set; }

        public string ToValue { get; set; }

        public virtual string UserName { get; set; }

        public DateTime Created { get; set; }
    }
}
