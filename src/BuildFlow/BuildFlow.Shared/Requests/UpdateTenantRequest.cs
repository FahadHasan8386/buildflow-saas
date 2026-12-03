using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BuildFlow.Shared.Requests
{
    public class UpdateTenantRequest
    {
        [Required(ErrorMessage = "Workspace name is required")]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Slug is required")]
        public string Slug { get; set; } = string.Empty;
    }
}
