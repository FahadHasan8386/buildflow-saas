using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BuildFlow.Shared.Requests
{
    public class RoleDto
    {
        [Required(ErrorMessage = "Role name is required")]
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
    }
}
