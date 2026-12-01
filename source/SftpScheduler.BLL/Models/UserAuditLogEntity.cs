using System.ComponentModel.DataAnnotations;

namespace SftpScheduler.BLL.Models
{
    public class UserAuditLogEntity
    {
        public UserAuditLogEntity()
        {
            this.Id = 0;
            this.UserId = String.Empty;
            this.PropertyName = String.Empty;
            this.FromValue = String.Empty;
            this.ToValue = String.Empty;
            this.UserName = String.Empty;
            this.Created = DateTime.UtcNow;
        }

        public UserAuditLogEntity(string userId, string propertyName, string? fromValue, string? toValue, string? userName) : this()
        {
            this.UserId = userId;
            this.PropertyName = propertyName;
            this.FromValue = fromValue ?? String.Empty;
            this.ToValue = toValue ?? String.Empty;
            this.UserName = userName ?? String.Empty;
        }

        public virtual int Id { get; set; }

        /// <summary>
        /// Id of the user account that was changed
        /// </summary>
        [Required]
        public virtual string UserId { get; set; }

        [Required]
        public virtual string PropertyName { get; set; }

        [Required]
        public virtual string FromValue { get; set; }

        [Required]
        public virtual string ToValue { get; set; }

        /// <summary>
        /// Name of the user who made the change
        /// </summary>
        [Required]
        public virtual string UserName { get; set; }

        public virtual DateTime Created { get; set; }
    }
}
