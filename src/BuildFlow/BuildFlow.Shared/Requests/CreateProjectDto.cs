using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BuildFlow.Shared.Requests
{
    public class CreateProjectDto
    {
        [Required(ErrorMessage = "Project name is required")]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Project code is required (e.g. BF)")]
        [MaxLength(10)]
        public string Code { get; set; } = string.Empty;

        public string? Description { get; set; }
    }
}
