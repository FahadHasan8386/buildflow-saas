using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BuildFlow.Shared.Requests
{
    public class UpdateWorkTaskDto
    {
        [Required(ErrorMessage = "Task title is required")]
        public string Title { get; set; } = string.Empty;

        public string? Description { get; set; }
        public string Status { get; set; } = "Todo";
        public string Priority { get; set; } = "Medium";
        public long? AssigneeMemberId { get; set; }
        public DateTime? DueDate { get; set; }
    }
}
