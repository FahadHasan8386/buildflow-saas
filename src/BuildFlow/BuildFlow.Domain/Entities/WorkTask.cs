using BuildFlow.Api.Domain.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BuildFlow.Domain.Entities
{
    public class WorkTask : BaseModel
    {
        public long TenantId { get; set; }
        public long ProjectId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string Status { get; set; } = "Todo";
        public string Priority { get; set; } = "Medium";
        public long? AssigneeMemberId { get; set; }
        public DateTime? DueDate { get; set; }
    }
}
