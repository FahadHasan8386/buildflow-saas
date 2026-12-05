using BuildFlow.Api.Domain.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BuildFlow.Domain.Entities
{
    public class Member : BaseModel
    {
        public long UserId { get; set; }
        public long TenantId { get; set; }
        public long RoleId { get; set; }
        public bool IsActive { get; set; } = true;
    }
}
