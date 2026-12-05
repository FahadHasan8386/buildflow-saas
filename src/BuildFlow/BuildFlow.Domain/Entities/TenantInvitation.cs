using BuildFlow.Api.Domain.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BuildFlow.Domain.Entities
{
    public class TenantInvitation : BaseModel
    {
        public long TenantId { get; set; }
        public string Email { get; set; } = string.Empty;
        public long RoleId { get; set; }
        public string Token { get; set; } = string.Empty;
        public long InvitedByUserId { get; set; }
        public string Status { get; set; } = "Pending";
        public DateTime ExpiresAt { get; set; }

        public bool IsExpired => DateTime.UtcNow >= ExpiresAt;
    }
}
