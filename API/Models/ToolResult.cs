using System;
using System.ComponentModel.DataAnnotations;

namespace API.Models
{
    public class ToolResult
    {
        [Key]
        public int Id { get; set; }

        public int UserId { get; set; }

        [Required]
        [MaxLength(50)]
        public string ToolType { get; set; } = string.Empty;

        public string Input { get; set; } = string.Empty;

        public string Output { get; set; } = string.Empty;

        [MaxLength(120)]
        public string Title { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public User? User { get; set; }
    }
}
