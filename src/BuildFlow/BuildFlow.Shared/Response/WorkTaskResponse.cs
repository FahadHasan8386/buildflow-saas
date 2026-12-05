using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BuildFlow.Shared.Response
{
    public class WorkTaskResponse
    {
        public long Id { get; set; }
        public long TenantId { get; set; }
        public long ProjectId { get; set; }
        public string ProjectCode { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string Status { get; set; } = string.Empty;
        public string Priority { get; set; } = string.Empty;
        public long? AssigneeMemberId { get; set; }
        public string? AssigneeName { get; set; }
        public DateTime? DueDate { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
